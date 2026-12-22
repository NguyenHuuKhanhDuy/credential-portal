using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Queries.GetRole;

public record GetRoleQuery(Guid Id) : IRequest<BaseResponse<RoleDetail>>;

public record RolePermissionDto(string Code, string? Scope);

public class RoleDetail
{
    public int Version { get; set; }
    public string? VersionedBy { get; set; }
    public DateTime? VersionedAt { get; set; }
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Audience { get; set; }
    public string Mark { get; set; } = string.Empty;
    public int Tint { get; set; }
    public bool IsSystem { get; set; }
    public bool IsDefault { get; set; }
    public bool RequiresTwoFactor { get; set; }
    public int MemberCount { get; set; }
    public List<RolePermissionDto> Permissions { get; set; } = [];
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
}

public class GetRoleHandler(IUnitOfWork uow, ILogger<GetRoleHandler> logger) : IRequestHandler<GetRoleQuery, BaseResponse<RoleDetail>>
{
    public async Task<BaseResponse<RoleDetail>> Handle(GetRoleQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<RoleDetail>();
        try
        {
            var role = await uow.Role.GetAll().AsNoTracking().Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == request.Id, ct);
            if (role is null)
            {
                response.NotFound(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }
            var members = await uow.UserRoles.CountAsync(x => x.RoleId == role.Id, ct);
            var updatedAt = role.UpdatedAt ?? (role.IsSystem ? null : role.CreatedAt);
            var updatedBy = role.UpdatedAt is not null ? role.UpdatedBy : role.CreatedBy;
            string? updatedByName = null;
            if (updatedAt is not null && Guid.TryParse(updatedBy, out var updatedById))
            {
                updatedByName = await uow.User.GetAll().AsNoTracking().Where(u => u.Id == updatedById).Select(u => u.FullName).FirstOrDefaultAsync(ct);
            }
            response.Ok(new RoleDetail
            {
                Version = role.Version, VersionedBy = role.VersionedBy, VersionedAt = role.VersionedAt,
                Id = role.Id, Name = role.Name!, Description = role.Description, Audience = role.Audience, Mark = role.Mark, Tint = role.Tint, IsSystem = role.IsSystem, IsDefault = role.IsDefault,
                RequiresTwoFactor = role.RequiresTwoFactor, MemberCount = members, UpdatedAt = updatedAt, UpdatedByName = updatedByName,
                Permissions = role.Permissions.Select(p => new RolePermissionDto(p.PermissionCode, p.Scope?.ToString().ToLowerInvariant())).OrderBy(p => p.Code).ToList()
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetRoleHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
