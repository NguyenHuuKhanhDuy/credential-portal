using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Users.Queries.ListUsers;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Queries.GetUser;

public record GetUserQuery(Guid Id) : IRequest<BaseResponse<UserListItem>>;

public class GetUserHandler(IUnitOfWork uow, UserScope scope, ILogger<GetUserHandler> logger, GrantGuard grant) : IRequestHandler<GetUserQuery, BaseResponse<UserListItem>>
{
    public async Task<BaseResponse<UserListItem>> Handle(GetUserQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<UserListItem>();
        try
        {
            var q = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking(), Perms.UsersView, ct);
            var u = await q.Where(x => x.Id == request.Id).Select(x => new { x.Id, x.Email, x.FullName, x.JobTitle, x.DepartmentId, Department = x.Department != null ? x.Department.Name : null, x.Status, x.LastActiveAt, x.TwoFactorEnabled }).FirstOrDefaultAsync(ct);
            if (u is null)
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }
            var roles = await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ur.UserId == u.Id select new RoleChip(r.Id, r.Name!, r.Tint)).ToListAsync(ct);
            var canManage = await grant.CanManageUserAsync(u.Id, ct);
            response.Ok(new UserListItem { Id = u.Id, Email = u.Email!, FullName = u.FullName, JobTitle = u.JobTitle, DepartmentId = u.DepartmentId, Department = u.Department, Status = u.Status, LastActiveAt = u.LastActiveAt, TwoFactorEnabled = u.TwoFactorEnabled, Roles = roles, CanManage = canManage });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetUserHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
