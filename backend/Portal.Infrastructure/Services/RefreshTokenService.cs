using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Infrastructure.Services;

public class RefreshTokenService(IUnitOfWork uow, ICurrentUser current, IOptions<AuthOptions> options, TimeProvider clock, IRealtimePublisher realtime) : IRefreshTokenService
{
    private readonly AuthOptions _o = options.Value;

    public static string Hash(string raw)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
    }

    private static string NewRaw()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    public async Task<IssuedRefreshToken> IssueNewSessionAsync(AppUser user, bool remember, CancellationToken ct = default)
    {
        var (label, kind) = DeviceParser.Parse(current.UserAgent);
        var issued = Create(user.Id, Guid.NewGuid(), null, remember, current.UserAgent, label, kind, current.IpAddress);
        uow.RefreshToken.Add(issued.Entity);
        await uow.SaveChangesAsync(ct);
        return issued;
    }

    public async Task<RotateResult> RotateAsync(string rawToken, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var hash = Hash(rawToken);
        var token = await uow.RefreshToken.GetAll().FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (token is null)
        {
            return new RotateResult(false, null, null, "unknown");
        }

        if (token.RevokedAt is not null)
        {
            // Reusing a rotated token: within the short grace window it is a race, outside it is suspected theft, so the whole family is revoked.
            var withinGrace = token.ReplacedById is not null && token.RevokedReason == "rotated" && (now - token.RevokedAt.Value).TotalSeconds <= _o.RefreshGraceSeconds;
            if (!withinGrace)
            {
                await RevokeFamilyAsync(token.FamilyId, "reuse_detected", ct);
                return new RotateResult(false, null, null, "reuse");
            }
            var child = await uow.RefreshToken.GetAll().FirstOrDefaultAsync(x => x.Id == token.ReplacedById && x.RevokedAt == null, ct);
            if (child is null)
            {
                return new RotateResult(false, null, null, "revoked");
            }
            // Issue the next token to the later request (same family) and invalidate the child so only one live token remains.
            return await RotateFromAsync(child, now, ct);
        }
        return await RotateFromAsync(token, now, ct);
    }

    private async Task<RotateResult> RotateFromAsync(RefreshToken token, DateTime now, CancellationToken ct)
    {
        if (token.ExpiresAt <= now)
        {
            return new RotateResult(false, null, null, "expired");
        }
        var user = await uow.User.GetAll().FirstOrDefaultAsync(u => u.Id == token.UserId, ct);
        if (user is null || user.Status != UserStatus.Active)
        {
            return new RotateResult(false, null, null, "user_inactive");
        }

        var (label, kind) = DeviceParser.Parse(current.UserAgent ?? token.UserAgent);
        var next = Create(token.UserId, token.FamilyId, token.Id, token.RememberDevice, current.UserAgent ?? token.UserAgent, label, kind, current.IpAddress ?? token.IpAddress);
        // Keep the session's absolute expiry: rotation must not extend it indefinitely.
        next.Entity.ExpiresAt = token.ExpiresAt;
        token.RevokedAt = now;
        token.RevokedReason = "rotated";
        token.ReplacedById = next.Entity.Id;
        token.LastUsedAt = now;
        uow.RefreshToken.Add(next.Entity);
        user.LastActiveAt = now;
        await uow.SaveChangesAsync(ct);
        return new RotateResult(true, next, user, null);
    }

    public async Task RevokeFamilyAsync(Guid familyId, string reason, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var rows = await uow.RefreshToken.GetAll().Where(x => x.FamilyId == familyId && x.RevokedAt == null).ToListAsync(ct);
        foreach (var r in rows)
        {
            r.RevokedAt = now;
            r.RevokedReason = reason;
        }
        await uow.SaveChangesAsync(ct);
        await AnnounceAsync(rows, reason, now);
    }

    public async Task RevokeAllForUserAsync(Guid userId, string reason, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var rows = await uow.RefreshToken.GetAll().Where(x => x.UserId == userId && x.RevokedAt == null).ToListAsync(ct);
        foreach (var r in rows)
        {
            r.RevokedAt = now;
            r.RevokedReason = reason;
        }
        await uow.SaveChangesAsync(ct);
        await AnnounceAsync(rows, reason, now);
    }

    /// <summary>Tells the browsers of the ended sessions. Signing out yourself needs no message, and neither does the session doing the revoking.</summary>
    private async Task AnnounceAsync(List<RefreshToken> revoked, string reason, DateTime at)
    {
        if (reason == "logout")
        {
            return;
        }
        var sessions = revoked.Select(r => r.FamilyId).Where(id => id != current.SessionId).Distinct().ToList();
        if (sessions.Count == 0)
        {
            return;
        }
        var byOther = current.UserId is not null && revoked.Any(r => r.UserId != current.UserId);
        await realtime.SessionRevokedAsync(sessions, reason, byOther ? current.DisplayName : null, at);
    }

    public Task<RefreshToken?> FindByRawAsync(string rawToken, CancellationToken ct = default)
    {
        var hash = Hash(rawToken);
        return uow.RefreshToken.GetAll().FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
    }

    private IssuedRefreshToken Create(Guid userId, Guid familyId, Guid? parentId, bool remember, string? ua, string? label, string? kind, string? ip)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var raw = NewRaw();
        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FamilyId = familyId,
            ParentId = parentId,
            TokenHash = Hash(raw),
            CreatedAt = now,
            ExpiresAt = now.AddDays(remember ? _o.RefreshTokenRememberDays : _o.RefreshTokenDays),
            RememberDevice = remember,
            UserAgent = ua?.Length > 500 ? ua[..500] : ua,
            DeviceLabel = label,
            DeviceKind = kind,
            IpAddress = ip,
        };
        return new IssuedRefreshToken(raw, entity);
    }
}

public static class DeviceParser
{
    public static (string Label, string Kind) Parse(string? ua)
    {
        if (string.IsNullOrWhiteSpace(ua))
        {
            return ("Unknown", "desktop");
        }
        var browser = ua.Contains("Edg/") ? "Edge" : ua.Contains("OPR/") ? "Opera" : ua.Contains("Firefox/") ? "Firefox" : ua.Contains("Chrome/") ? "Chrome" : ua.Contains("Safari/") ? "Safari" : "Browser";
        var os = ua.Contains("Windows") ? "Windows" : ua.Contains("Android") ? "Android" : ua.Contains("iPhone") || ua.Contains("iPad") ? "iOS" : ua.Contains("Mac OS") ? "macOS" : ua.Contains("Linux") ? "Linux" : "Unknown";
        var kind = ua.Contains("Mobi") || os is "Android" or "iOS" ? "phone" : "desktop";
        return ($"{browser} · {os}", kind);
    }
}
