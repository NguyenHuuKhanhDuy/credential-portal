using Portal.Application.Localization;
using Portal.Application.Features.Audit.Queries;
using Portal.Application.Common.Extensions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Audit.Queries.ListAuditLogs;

public record ListAuditLogsQuery(string? Search, Guid? ActorId, AuditAction? Action, string? EntityType, DateTime? From, DateTime? To) : PagingRequest, IRequest<BasePagingResponse<AuditLogDto>>;

public class AuditLogDto
{
    public Guid Id { get; set; }
    public DateTime At { get; set; }
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = string.Empty;

    /// <summary>Readable name of the entity type in the current language.</summary>
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }

    /// <summary>Display name of the entity the entry points at (user, role or department).</summary>
    public string? TargetName { get; set; }
    public string? Summary { get; set; }
    public string? Changes { get; set; }
    public string? TraceId { get; set; }
    public string? IpAddress { get; set; }
}

public static class AuditQuery
{
    public static IQueryable<AuditLog> Filter(IQueryable<AuditLog> q, string? search, Guid? actorId, AuditAction? action, string? entityType, DateTime? from, DateTime? to)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(a => a.ActorName.ToLower().Contains(s) || (a.Summary != null && a.Summary.ToLower().Contains(s)) || a.EntityType.ToLower().Contains(s));
        }
        if (actorId is not null)
        {
            q = q.Where(a => a.ActorId == actorId);
        }
        if (action is not null)
        {
            q = q.Where(a => a.Action == action);
        }
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            q = q.Where(a => a.EntityType == entityType);
        }
        if (from is not null)
        {
            q = q.Where(a => a.At >= DateTime.SpecifyKind(from.Value, DateTimeKind.Utc));
        }
        if (to is not null)
        {
            // "to" is the first instant after the range, so a whole day is [00:00, next 00:00).
            q = q.Where(a => a.At < DateTime.SpecifyKind(to.Value, DateTimeKind.Utc));
        }
        return q;
    }
}

public class ListAuditLogsHandler(IUnitOfWork uow, LabelCatalog labels, ILogger<ListAuditLogsHandler> logger) : IRequestHandler<ListAuditLogsQuery, BasePagingResponse<AuditLogDto>>
{
    public async Task<BasePagingResponse<AuditLogDto>> Handle(ListAuditLogsQuery request, CancellationToken ct)
    {
        var response = new BasePagingResponse<AuditLogDto>();
        try
        {
            var q = AuditQuery.Filter(uow.AuditLog.GetAll().AsNoTracking(), request.Search, request.ActorId, request.Action, request.EntityType, request.From, request.To);
            var page = await q.OrderByDescending(a => a.At).ToListAsPageAsync(request.Page, request.Limit, ct);
            var targets = await AuditTargetNames.ResolveAsync(uow, page.Data.Select(a => (a.EntityType, a.EntityId)), ct);
            response.Ok(page.Data.Select(a => new AuditLogDto { TargetName = AuditTargetNames.Find(targets, a.EntityType, a.EntityId), EntityName = labels.AuditEntity(a.EntityType), Id = a.Id, At = a.At, ActorId = a.ActorId, ActorName = a.ActorName, Action = a.Action, EntityType = a.EntityType, EntityId = a.EntityId, Summary = a.Summary, Changes = a.Changes, TraceId = a.TraceId, IpAddress = a.IpAddress }).ToList());
            response.WithPaging(page.Paging);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListAuditLogsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
