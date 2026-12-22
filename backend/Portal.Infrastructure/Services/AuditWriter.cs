using System.Text.Json;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Infrastructure.Services;

public class AuditWriter(IUnitOfWork uow, ICurrentUser current, TimeProvider time) : IAuditWriter
{
    public async Task WriteAsync(AuditAction action, string entityType, string? entityId, string summary, object? details = null, Guid? actorId = null, string? actorName = null, CancellationToken ct = default)
    {
        uow.AuditLog.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            At = time.GetUtcNow().UtcDateTime,
            ActorId = actorId ?? current.UserId,
            ActorName = actorName ?? current.DisplayName,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary,
            Changes = details is null ? null : JsonSerializer.Serialize(details),
            TraceId = current.TraceId,
            IpAddress = current.IpAddress,
            DeviceLabel = DeviceParser.Parse(current.UserAgent).Label,
            SessionId = current.SessionId,
        });
        await uow.SaveChangesAsync(ct);
    }
}
