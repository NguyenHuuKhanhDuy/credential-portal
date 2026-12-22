using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Notifications;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Infrastructure.Services;

public class UserNotifier(IUnitOfWork uow, IEmailJobScheduler emails, ILogger<UserNotifier> logger, TimeProvider time, IRealtimePublisher realtime) : IUserNotifier
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task PublishAsync(string type, IReadOnlyDictionary<string, string> args, string? path, Guid? actorId, IReadOnlyCollection<Guid>? onlyUsers = null, CancellationToken ct = default)
    {
        try
        {
            var definition = NotificationTypes.Find(type);
            if (definition is null)
            {
                return;
            }

            var recipients = await RecipientsAsync(definition, actorId, onlyUsers, ct);
            if (recipients.Count == 0)
            {
                return;
            }

            var prefs = await uow.NotificationPreference.GetAll().AsNoTracking()
                .Where(p => p.Type == type && recipients.Contains(p.UserId))
                .ToDictionaryAsync(p => p.UserId, ct);

            var now = time.GetUtcNow().UtcDateTime;
            var created = new List<(Notification Row, bool Email)>();
            foreach (var userId in recipients)
            {
                prefs.TryGetValue(userId, out var pref);
                var inApp = definition.Mandatory || (pref?.InApp ?? definition.DefaultInApp);
                var email = definition.Mandatory || (pref?.Email ?? definition.DefaultEmail);
                if (!inApp && !email)
                {
                    continue;
                }

                var row = new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Type = type,
                    ArgsJson = JsonSerializer.Serialize(args, Json),
                    Path = path,
                    InApp = inApp,
                    CreatedAt = now,
                    ReadAt = inApp ? null : now,
                };
                uow.Notification.Add(row);
                created.Add((row, email));
            }

            await uow.SaveChangesAsync(ct);
            foreach (var item in created)
            {
                if (item.Row.InApp)
                {
                    await realtime.NotificationNewAsync(item.Row.UserId, new RealtimeNotification(item.Row.Id, type, args, path, definition.ActionRequired));
                }
                if (item.Email)
                {
                    emails.EnqueueNotification(item.Row.Id);
                }
            }
        }
        catch (Exception ex)
        {
            // A failed notification must never fail the action that caused it.
            logger.LogError(ex, "Could not publish notification {Type}", type);
        }
    }

    private async Task<List<Guid>> RecipientsAsync(NotificationTypeDefinition definition, Guid? actorId, IReadOnlyCollection<Guid>? onlyUsers, CancellationToken ct)
    {
        var active = uow.User.GetAll().AsNoTracking().Where(u => u.Status == UserStatus.Active);
        if (onlyUsers is not null)
        {
            return await active.Where(u => onlyUsers.Contains(u.Id)).Select(u => u.Id).ToListAsync(ct);
        }

        if (definition.Permission is null)
        {
            return await active.Select(u => u.Id).ToListAsync(ct);
        }

        var holders = from ur in uow.UserRoles
                      join rp in uow.RolePermission.GetAll() on ur.RoleId equals rp.RoleId
                      where rp.PermissionCode == definition.Permission
                      select ur.UserId;
        var query = active.Where(u => holders.Contains(u.Id));
        if (actorId is { } actor)
        {
            query = query.Where(u => u.Id != actor);
        }
        return await query.Select(u => u.Id).ToListAsync(ct);
    }
}
