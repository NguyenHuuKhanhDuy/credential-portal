using System.Linq.Expressions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials;

public static class CredentialStatus
{
    public const string Waiting = "waiting";
    public const string Opened = "opened";
    public const string Received = "received";
    public const string Unviewed = "unviewed";
    public const string Partial = "partial";
    public const string UsedUp = "usedUp";
    public const string Expired = "expired";
    public const string Revoked = "revoked";
    public const string Locked = "locked";

    public static string Of(CredentialLink link, DateTime now)
    {
        if (link.RevokedAt is not null)
        {
            return Revoked;
        }
        if (link.Kind == CredentialLinkKind.Request)
        {
            if (link.SubmittedAt is not null)
            {
                return Received;
            }
        }
        else if (link.ViewsUsed >= link.MaxViews)
        {
            return UsedUp;
        }
        if (link.ExpiresAt <= now)
        {
            return Expired;
        }
        if (link.LockedAt is not null)
        {
            return Locked;
        }
        if (link.Kind == CredentialLinkKind.Share)
        {
            return link.ViewsUsed > 0 ? Partial : Unviewed;
        }
        return link.FirstOpenedAt is not null ? Opened : Waiting;
    }

    /// <summary>A partner may still use the link (a locked one too, once it is unlocked).</summary>
    public static bool IsLive(CredentialLink link, DateTime now)
    {
        var status = Of(link, now);
        return status is Waiting or Opened or Unviewed or Partial or Locked;
    }

    /// <summary>The list filter of the request screen: waiting, received or closed.</summary>
    public static Expression<Func<CredentialLink, bool>> RequestFilter(string filter, DateTime now)
    {
        switch (filter)
        {
            case "waiting":
                return x => x.RevokedAt == null && x.SubmittedAt == null && x.ExpiresAt > now;
            case "received":
                return x => x.RevokedAt == null && x.SubmittedAt != null;
            case "closed":
                return x => x.RevokedAt != null || (x.SubmittedAt == null && x.ExpiresAt <= now);
            default:
                return x => true;
        }
    }

    /// <summary>The list filter of the share screen: active or closed.</summary>
    public static Expression<Func<CredentialLink, bool>> ShareFilter(string filter, DateTime now)
    {
        switch (filter)
        {
            case "active":
                return x => x.RevokedAt == null && x.ViewsUsed < x.MaxViews && x.ExpiresAt > now;
            case "closed":
                return x => x.RevokedAt != null || x.ViewsUsed >= x.MaxViews || x.ExpiresAt <= now;
            default:
                return x => true;
        }
    }
}
