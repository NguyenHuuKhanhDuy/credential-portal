using System.Text.Json;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Services;

public static class CredentialEvents
{
    public const string Created = "created";
    public const string Opened = "opened";
    public const string CodeSent = "code_sent";
    public const string CodeResent = "code_resent";
    public const string CodeAccepted = "code_accepted";
    public const string CodeRejected = "code_rejected";
    public const string Locked = "locked";
    public const string Unlocked = "unlocked";
    public const string Submitted = "submitted";
    public const string Viewed = "viewed";
    public const string Revealed = "revealed";
    public const string Copied = "copied";
    public const string Downloaded = "downloaded";
    public const string Extended = "extended";
    public const string Revoked = "revoked";
    public const string Purged = "purged";
    public const string Deleted = "content_deleted";
    public const string NewPasscode = "new_passcode";
}

/// <summary>The activity of a link, the activity log, the owner's notifications and the live update of an open page.</summary>
public class CredentialActivity(IUnitOfWork uow, IAuditWriter audit, IUserNotifier notifier, IRealtimePublisher realtime, ICurrentUser current, TimeProvider time)
{
    public const string AuditEntity = "CredentialLink";

    /// <summary>Adds a line to the link's activity; the caller saves. Never pass a value in the arguments.</summary>
    public void Add(CredentialLink link, string type, string? actorName = null, Dictionary<string, string>? args = null)
    {
        uow.CredentialEvent.Add(new CredentialEvent
        {
            Id = Guid.NewGuid(),
            LinkId = link.Id,
            At = time.GetUtcNow().UtcDateTime,
            Type = type,
            ActorName = actorName,
            Args = args is null ? null : JsonSerializer.Serialize(args),
            IpAddress = current.IpAddress,
            Device = DeviceOf(current.UserAgent),
        });
    }

    public async Task AuditAsync(CredentialLink link, AuditAction action, string summary, string? field = null, CancellationToken ct = default)
    {
        var details = field is null ? null : new[] { new { field = "field", old = (string?)null, @new = field, secret = false } };
        await audit.WriteAsync(action, AuditEntity, link.Id.ToString(), summary, details, ct: ct);
    }

    public async Task NotifyOwnerAsync(CredentialLink link, string type, CancellationToken ct = default)
    {
        var args = new Dictionary<string, string> { ["title"] = link.Title, ["recipient"] = link.RecipientName };
        await notifier.PublishAsync(type, args, PathOf(link), null, [link.CreatedById], ct);
    }

    public async Task ChangedAsync(CredentialLink link)
    {
        var by = current.UserId is null ? link.RecipientName : current.DisplayName;
        await realtime.EntityChangedAsync(new RealtimeEntityChange(RealtimeEntities.CredentialLink, link.Id.ToString(), 0, by, time.GetUtcNow().UtcDateTime));
    }

    public static string PathOf(CredentialLink link)
    {
        var list = link.Kind == CredentialLinkKind.Request ? "requests" : "shares";
        return $"/admin/credentials/{list}/{link.Id}";
    }

    public static string? DeviceOf(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }
        var browser = Match(userAgent, [("Edg/", "Edge"), ("OPR/", "Opera"), ("Firefox/", "Firefox"), ("Chrome/", "Chrome"), ("Safari/", "Safari")]);
        var system = Match(userAgent, [("Windows", "Windows"), ("Android", "Android"), ("iPhone", "iOS"), ("iPad", "iPadOS"), ("Mac OS X", "macOS"), ("Linux", "Linux")]);
        return string.Join(", ", new[] { browser, system }.Where(x => x is not null));
    }

    private static string? Match(string userAgent, (string Token, string Name)[] known)
    {
        foreach (var (token, name) in known)
        {
            if (userAgent.Contains(token, StringComparison.Ordinal))
            {
                return name;
            }
        }
        return null;
    }
}
