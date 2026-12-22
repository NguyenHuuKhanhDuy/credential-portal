using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Queries.GetAdminContact;

public record GetAdminContactQuery : IRequest<BaseResponse<AdminContactDto>>;

public class AdminContactDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
}

/// <summary>Someone who can grant permissions (holds roles.manage): shown on the 403 screen as the person to ask.</summary>
public class GetAdminContactHandler(IUnitOfWork uow, ICurrentUser current, ILogger<GetAdminContactHandler> logger)
    : IRequestHandler<GetAdminContactQuery, BaseResponse<AdminContactDto>>
{
    public async Task<BaseResponse<AdminContactDto>> Handle(GetAdminContactQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<AdminContactDto>();
        try
        {
            if (current.UserId is null)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var contact = await (
                from ur in uow.UserRoles
                join r in uow.Role.GetAll() on ur.RoleId equals r.Id
                join rp in uow.RolePermission.GetAll() on r.Id equals rp.RoleId
                join u in uow.User.GetAll() on ur.UserId equals u.Id
                where rp.PermissionCode == "roles.manage" && u.Status == UserStatus.Active && u.Email != null
                orderby r.IsSystem descending, u.FullName
                select new AdminContactDto { FullName = u.FullName, Email = u.Email!, RoleName = r.Name! })
                .AsNoTracking()
                .FirstOrDefaultAsync(ct);

            if (contact is null)
            {
                response.NotFound(ErrorCode.ADMIN_CONTACT_NOT_FOUND);
                return response;
            }

            response.Ok(contact);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetAdminContactHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
