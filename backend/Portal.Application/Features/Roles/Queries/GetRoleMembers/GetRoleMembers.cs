using Portal.Application.Common.Extensions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Queries.GetRoleMembers;

public record GetRoleMembersQuery(Guid RoleId) : PagingRequest, IRequest<BasePagingResponse<RoleMemberDto>>;

public class RoleMemberDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Department { get; set; }
    public UserStatus Status { get; set; }
}

public class GetRoleMembersHandler(IUnitOfWork uow, ILogger<GetRoleMembersHandler> logger) : IRequestHandler<GetRoleMembersQuery, BasePagingResponse<RoleMemberDto>>
{
    public async Task<BasePagingResponse<RoleMemberDto>> Handle(GetRoleMembersQuery request, CancellationToken ct)
    {
        var response = new BasePagingResponse<RoleMemberDto>();
        try
        {
            if (!await uow.Role.GetAll().AnyAsync(r => r.Id == request.RoleId, ct))
            {
                response.NotFound(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }
            var q = from ur in uow.UserRoles join u in uow.User.GetAll().AsNoTracking() on ur.UserId equals u.Id where ur.RoleId == request.RoleId select u;
            var page = await q.OrderBy(u => u.FullName)
                .Select(u => new RoleMemberDto { Id = u.Id, FullName = u.FullName, Email = u.Email!, Department = u.Department != null ? u.Department.Name : null, Status = u.Status })
                .ToListAsPageAsync(request.Page, request.Limit, ct);
            response.Ok(page.Data);
            response.WithPaging(page.Paging);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetRoleMembersHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
