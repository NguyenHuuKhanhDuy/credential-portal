using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Credentials.Services;
using Portal.Application.Features.Notifications;
using Portal.Application.Features.Settings;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Public;

/// <summary>What the public handlers share: finding a link by token, visits and the steps after a passed check.</summary>
public class PublicLinkService(IUnitOfWork uow, ICredentialCrypto crypto, ISettingsService settings, CredentialContent content, CredentialActivity activity, ICurrentUser current, TimeProvider time)
{
    public DateTime Now
    {
        get
        {
            return time.GetUtcNow().UtcDateTime;
        }
    }

    public async Task<CredentialSettings> RulesAsync(CancellationToken ct)
    {
        return await settings.GetAsync<CredentialSettings>(SettingsKeys.Credentials, ct);
    }

    public async Task<CompanySettings> CompanyAsync(CancellationToken ct)
    {
        return await settings.GetAsync<CompanySettings>(SettingsKeys.Company, ct);
    }

    public async Task<CredentialLink?> FindAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 100)
        {
            return null;
        }
        var hash = crypto.Hash(token);
        return await uow.CredentialLink.GetAll().Include(l => l.CreatedBy).ThenInclude(u => u!.Department).FirstOrDefaultAsync(l => l.TokenHash == hash, ct);
    }

    /// <summary>A link a partner may still start on; a locked one counts, so the page can say so.</summary>
    public async Task<CredentialLink?> FindLiveAsync(string? token, CancellationToken ct)
    {
        var link = await FindAsync(token, ct);
        return link is not null && CredentialStatus.IsLive(link, Now) ? link : null;
    }

    /// <summary>
    /// The visit behind a session token. A share link may be used up by this very visit, so only revoking and expiry
    /// end it early.
    /// </summary>
    public async Task<(CredentialLink Link, CredentialSession Session)?> FindVisitAsync(string? token, string? sessionToken, CancellationToken ct)
    {
        var link = await FindAsync(token, ct);
        if (link is null || string.IsNullOrWhiteSpace(sessionToken) || sessionToken.Length > 100)
        {
            return null;
        }
        var now = Now;
        if (link.RevokedAt is not null || link.ExpiresAt <= now || link.LockedAt is not null)
        {
            return null;
        }
        var hash = crypto.Hash(sessionToken);
        var session = await uow.CredentialSession.GetAll().FirstOrDefaultAsync(s => s.TokenHash == hash && s.LinkId == link.Id, ct);
        if (session is null || session.EndedAt is not null || session.ExpiresAt <= now)
        {
            return null;
        }
        return (link, session);
    }

    /// <summary>
    /// Records a passed check: counts a view on a share link, opens a session and saves. The values are read before
    /// anything is counted, so a secret store that is down does not use up a view.
    /// </summary>
    public async Task<PublicVisit> StartVisitAsync(CredentialLink link, CancellationToken ct)
    {
        var share = link.Kind == CredentialLinkKind.Share;
        var rules = await RulesAsync(ct);
        var fields = await uow.CredentialField.GetAll().AsNoTracking().Include(f => f.Value).Where(f => f.LinkId == link.Id).OrderBy(f => f.SortOrder).ToListAsync(ct);
        var shown = new List<PublicField>();
        foreach (var field in fields)
        {
            var item = new PublicField { Id = field.Id, Spec = field.Spec };
            if (share && field.Value is { } value)
            {
                item.Value = value.FileKey is null ? await content.ReadTextAsync(value, ct) : null;
                item.Passphrase = await content.ReadPassphraseAsync(value, ct);
                item.FileName = value.FileName;
                item.FileSize = value.FileSize;
                item.Fingerprint = value.Fingerprint;
                item.KeyInfo = value.KeyInfo;
            }
            shown.Add(item);
        }

        var now = Now;
        var token = crypto.NewSessionToken();
        var minutes = share ? CredentialLimits.ShareSessionMinutes : CredentialLimits.RequestSessionMinutes;
        var expires = now.AddMinutes(minutes) < link.ExpiresAt ? now.AddMinutes(minutes) : link.ExpiresAt;
        uow.CredentialSession.Add(new CredentialSession { Id = Guid.NewGuid(), LinkId = link.Id, TokenHash = crypto.Hash(token), CreatedAt = now, ExpiresAt = expires });

        if (share)
        {
            link.ViewsUsed++;
            uow.CredentialView.Add(new CredentialView
            {
                Id = Guid.NewGuid(),
                LinkId = link.Id,
                Number = link.ViewsUsed,
                At = now,
                IpAddress = current.IpAddress,
                Device = CredentialActivity.DeviceOf(current.UserAgent),
            });
            activity.Add(link, CredentialEvents.Viewed, args: new Dictionary<string, string> { ["number"] = link.ViewsUsed.ToString(), ["max"] = link.MaxViews.ToString() });
        }
        await uow.SaveChangesAsync(ct);

        if (share)
        {
            if (link.NotifyViewed)
            {
                await activity.NotifyOwnerAsync(link, NotificationTypes.CredentialViewed, ct);
            }
            if (link.NotifyUsedUp && link.ViewsUsed >= link.MaxViews)
            {
                await activity.NotifyOwnerAsync(link, NotificationTypes.CredentialUsedUp, ct);
            }
            await activity.ChangedAsync(link);
        }

        return new PublicVisit
        {
            SessionToken = token,
            ExpiresAt = expires,
            Fields = shown,
            ViewNumber = link.ViewsUsed,
            MaxViews = link.MaxViews,
            MaxFileMb = rules.MaxFileMb,
            FileExtensions = rules.FileExtensions,
        };
    }

    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0)
        {
            return "•••";
        }
        return email[..Math.Min(2, at)] + "•••" + email[at..];
    }
}
