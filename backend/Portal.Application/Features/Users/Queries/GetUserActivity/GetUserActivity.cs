using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Localization;
using Portal.Application.Common.Services;
using Portal.Application.Features.Audit.Queries.ListAuditLogs;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Queries.GetUserActivity;

public record GetUserActivityQuery(Guid Id) : PagingRequest, IRequest<BasePagingResponse<AuditLogDto>>;

/// <summary>Actions the person performed (as actor), newest first.</summary>
public class GetUserActivityHandler(IUnitOfWork uow, UserScope scope, LabelCatalog labels, ILogger<GetUserActivityHandler> logger) : IRequestHandler<GetUserActivityQuery, BasePagingResponse<AuditLogDto>>
{
    public async Task<BasePagingResponse<AuditLogDto>> Handle(GetUserActivityQuery request, CancellationToken ct)
    {
        var response = new BasePagingResponse<AuditLogDto>();
        try
        {
            var visible = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking(), Perms.UsersView, ct);
            if (!await visible.AnyAsync(u => u.Id == request.Id, ct))
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }

            var page = await uow.AuditLog.GetAll().AsNoTracking()
                .Where(a => a.ActorId == request.Id)
                .OrderByDescending(a => a.At)
                .Select(a => new AuditLogDto
                {
                    Id = a.Id,
                    At = a.At,
                    ActorId = a.ActorId,
                    ActorName = a.ActorName,
                    Action = a.Action,
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    Summary = a.Summary,
                    TraceId = a.TraceId,
                    IpAddress = a.IpAddress,
                })
                .ToListAsPageAsync(request.Page, request.Limit, ct);
            foreach (var row in page.Data)
            {
                row.EntityName = labels.AuditEntity(row.EntityType);
            }
            response.Ok(page.Data);
            response.WithPaging(page.Paging);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetUserActivityHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
