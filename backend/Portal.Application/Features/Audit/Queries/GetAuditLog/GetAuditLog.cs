using Portal.Application.Localization;
using Portal.Application.Features.Audit.Queries;
using System.Text.Json;
using System.Text.RegularExpressions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Audit.Queries.GetAuditLog;

public record GetAuditLogQuery(Guid Id) : IRequest<BaseResponse<AuditLogDetail>>;

public class AuditChange
{
    public string Field { get; set; } = string.Empty;

    /// <summary>Readable field name in the current language; empty when the field has no label.</summary>
    public string? FieldName { get; set; }
    public string? Old { get; set; }
    public string? New { get; set; }

    /// <summary>The value is hidden; the screen shows that it changed.</summary>
    public bool Secret { get; set; }
}

public class AuditLogDetail
{
    public Guid Id { get; set; }
    public DateTime At { get; set; }
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string? ActorRole { get; set; }
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? TargetName { get; set; }
    public string? Summary { get; set; }
    public string? TraceId { get; set; }
    public string? IpAddress { get; set; }
    public string? DeviceLabel { get; set; }
    public Guid? SessionId { get; set; }
    public List<AuditChange> Changes { get; set; } = [];
}

public class GetAuditLogHandler(IUnitOfWork uow, LabelCatalog labels, ILogger<GetAuditLogHandler> logger) : IRequestHandler<GetAuditLogQuery, BaseResponse<AuditLogDetail>>
{
    private static readonly Regex SecretName = new("password|secret|token|hash|recovery|key", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task<BaseResponse<AuditLogDetail>> Handle(GetAuditLogQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<AuditLogDetail>();
        try
        {
            var log = await uow.AuditLog.GetAll().AsNoTracking().FirstOrDefaultAsync(a => a.Id == request.Id, ct);
            if (log is null)
            {
                response.NotFound(ErrorCode.NOT_FOUND);
                return response;
            }

            var detail = new AuditLogDetail
            {
                Id = log.Id,
                At = log.At,
                ActorId = log.ActorId,
                ActorName = log.ActorName,
                Action = log.Action,
                EntityType = log.EntityType,
                EntityName = labels.AuditEntity(log.EntityType),
                EntityId = log.EntityId,
                Summary = log.Summary,
                TraceId = log.TraceId,
                IpAddress = log.IpAddress,
                DeviceLabel = log.DeviceLabel,
                SessionId = log.SessionId,
                Changes = ParseChanges(log.Changes),
            };

            if (log.ActorId is { } actorId)
            {
                detail.ActorRole = await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ur.UserId == actorId orderby r.IsSystem descending, r.Name select r.Name).FirstOrDefaultAsync(ct);
            }
            foreach (var change in detail.Changes)
            {
                change.FieldName = labels.AuditField(log.EntityType, change.Field);
            }
            var targets = await AuditTargetNames.ResolveAsync(uow, [(log.EntityType, log.EntityId)], ct);
            detail.TargetName = AuditTargetNames.Find(targets, log.EntityType, log.EntityId);
            response.Ok(detail);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetAuditLogHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private static List<AuditChange> ParseChanges(string? json)
    {
        var list = new List<AuditChange>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return list;
        }

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object || !TryGet(item, "field", out var field))
                {
                    continue;
                }
                var name = field.GetString() ?? string.Empty;
                var flagged = TryGet(item, "secret", out var s) && s.ValueKind == JsonValueKind.True;
                var secret = flagged || SecretName.IsMatch(name);
                list.Add(new AuditChange
                {
                    Field = name,
                    Old = secret ? null : Text(item, "old"),
                    New = secret ? null : Text(item, "new"),
                    Secret = secret,
                });
            }
            return list;
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in root.EnumerateObject())
            {
                var secret = SecretName.IsMatch(property.Name);
                list.Add(new AuditChange { Field = property.Name, New = secret ? null : property.Value.ToString(), Secret = secret });
            }
        }
        return list;
    }

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static string? Text(JsonElement element, string name)
    {
        if (!TryGet(element, name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }
        return value.ToString();
    }
}
