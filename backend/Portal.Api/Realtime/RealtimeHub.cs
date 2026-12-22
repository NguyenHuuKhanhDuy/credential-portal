using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Application.Features.Credentials.Services;
using Portal.Application.Permissions;

namespace Portal.Api.Realtime;

/// <summary>One connection per open tab. It joins the person, their sign-in session and the records the tab is showing.</summary>
[Authorize]
public class RealtimeHub(IUnitOfWork uow, IPermissionService permissions, CredentialAccess access) : Hub
{
    public const string Path = "/hubs/realtime";

    public static string UserGroup(Guid id)
    {
        return $"user:{id}";
    }

    public static string SessionGroup(Guid id)
    {
        return $"session:{id}";
    }

    public static string EntityGroup(string type, string id)
    {
        return $"entity:{type}:{id}";
    }

    public override async Task OnConnectedAsync()
    {
        // An access token outlives a revoked session by a few minutes, so the session itself is checked.
        if (!Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out var userId)
            || !Guid.TryParse(Context.User?.FindFirst(ApplicationConstant.Claims.SessionId)?.Value, out var sessionId)
            || !await uow.RefreshToken.GetAll().AnyAsync(t => t.FamilyId == sessionId && t.RevokedAt == null, Context.ConnectionAborted))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));
        await Groups.AddToGroupAsync(Context.ConnectionId, SessionGroup(sessionId));
        await base.OnConnectedAsync();
    }

    public async Task Watch(string type, string id)
    {
        if (type == RealtimeEntities.CredentialLink)
        {
            await WatchCredentialLinkAsync(id);
            return;
        }
        var permission = type switch
        {
            RealtimeEntities.User => Perms.UsersView,
            RealtimeEntities.Role => Perms.RolesView,
            RealtimeEntities.Department => Perms.DepartmentsView,
            RealtimeEntities.Settings or RealtimeEntities.EmailTemplate => Perms.SettingsView,
            _ => null,
        };
        if (permission is null || !Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out var userId))
        {
            return;
        }
        var own = type == RealtimeEntities.User && string.Equals(id, userId.ToString(), StringComparison.OrdinalIgnoreCase);
        if (own || await permissions.HasAsync(userId, permission, Context.ConnectionAborted))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, EntityGroup(type, id));
        }
    }

    /// <summary>A link may only be watched by someone who may open it, so the person's data scope is applied.</summary>
    private async Task WatchCredentialLinkAsync(string id)
    {
        if (!Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out var userId) || !Guid.TryParse(id, out var linkId))
        {
            return;
        }
        if (await access.CanViewAsync(linkId, userId, Context.ConnectionAborted))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, EntityGroup(RealtimeEntities.CredentialLink, id));
        }
    }

    public async Task Unwatch(string type, string id)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, EntityGroup(type, id));
    }
}
