using Portal.Application.Common.Extensions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Queries.GetRoleHistory;

public record GetRoleHistoryQuery(Guid RoleId) : PagingRequest, IRequest<BasePagingResponse<RoleHistoryItem>>;

public class RoleHistoryItem
{
    public Guid Id { get; set; }
    public DateTime At { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public AuditAction Action { get; set; }
    public string? Summary { get; set; }
    public string? Changes { get; set; }
}

public class GetRoleHistoryHandler(IUnitOfWork uow, ILogger<GetRoleHistoryHandler> logger) : IRequestHandler<GetRoleHistoryQuery, BasePagingResponse<RoleHistoryItem>>
{
    public async Task<BasePagingResponse<RoleHistoryItem>> Handle(GetRoleHistoryQuery request, CancellationToken ct)
    {
        var response = new BasePagingResponse<RoleHistoryItem>();
        try
        {
            if (!await uow.Role.GetAll().AnyAsync(r => r.Id == request.RoleId, ct))
            {
                response.NotFound(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }

            var id = request.RoleId.ToString();

            // Entity changes are written by the interceptor as "AppRole"; permission changes are written explicitly as "Role".
            var query = uow.AuditLog.GetAll().AsNoTracking().Where(a => (a.EntityType == "AppRole" || a.EntityType == "Role") && a.EntityId == id);
            var page = await query.OrderByDescending(a => a.At)
                .Select(a => new RoleHistoryItem { Id = a.Id, At = a.At, ActorName = a.ActorName, Action = a.Action, Summary = a.Summary, Changes = a.Changes })
                .ToListAsPageAsync(request.Page, request.Limit, ct);
            response.Ok(page.Data);
            response.WithPaging(page.Paging);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetRoleHistoryHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
