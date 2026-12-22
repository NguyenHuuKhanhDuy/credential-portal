using Microsoft.AspNetCore.SignalR;
using Portal.Application.Common.Interfaces;

namespace Portal.Api.Realtime;

public class SignalRPublisher(IHubContext<RealtimeHub> hub, ILogger<SignalRPublisher> logger) : IRealtimePublisher
{
    public Task NotificationNewAsync(Guid userId, RealtimeNotification notification)
    {
        return SendAsync("notification.new", () => hub.Clients.Group(RealtimeHub.UserGroup(userId)).SendAsync("notification.new", notification));
    }

    public Task ExportReadyAsync(Guid userId, RealtimeExport export)
    {
        return SendAsync("export.ready", () => hub.Clients.Group(RealtimeHub.UserGroup(userId)).SendAsync("export.ready", export));
    }

    public Task SessionRevokedAsync(IReadOnlyCollection<Guid> sessionIds, string reason, string? by, DateTime at)
    {
        var groups = sessionIds.Select(RealtimeHub.SessionGroup).ToList();
        return SendAsync("session.revoked", () => hub.Clients.Groups(groups).SendAsync("session.revoked", new { reason, by, at }));
    }

    public Task PermissionsChangedAsync(IReadOnlyCollection<Guid> userIds, string? by, DateTime at)
    {
        var groups = userIds.Select(RealtimeHub.UserGroup).ToList();
        return SendAsync("permissions.changed", () => hub.Clients.Groups(groups).SendAsync("permissions.changed", new { by, at }));
    }

    public Task EntityChangedAsync(RealtimeEntityChange change)
    {
        return SendAsync("entity.changed", () => hub.Clients.Group(RealtimeHub.EntityGroup(change.Type, change.Id)).SendAsync("entity.changed", change));
    }

    private async Task SendAsync(string name, Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not push {Event}", name);
        }
    }
}
