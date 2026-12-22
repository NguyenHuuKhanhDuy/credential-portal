using Portal.Application.Common.Services;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Roles.Commands.CreateRole;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Commands.DuplicateRole;

public record DuplicateRoleCommand(Guid Id) : IRequest<BaseResponse<CreateRoleResponse>>;

public class DuplicateRoleHandler(IUnitOfWork uow, ILogger<DuplicateRoleHandler> logger, GrantGuard grant) : IRequestHandler<DuplicateRoleCommand, BaseResponse<CreateRoleResponse>>
{
    private const string CopySuffix = "(bản sao)";

    public async Task<BaseResponse<CreateRoleResponse>> Handle(DuplicateRoleCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<CreateRoleResponse>();
        try
        {
            var source = await uow.Role.GetAll().AsNoTracking().Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == request.Id, ct);
            if (source is null)
            {
                response.NotFound(ErrorCode.ROLE_NOT_FOUND);
                return response;
            }

            if (!await grant.CoversAsync(source.Permissions.Select(p => (p.PermissionCode, p.Scope)), ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            var baseName = $"{source.Name} {CopySuffix}";
            var name = baseName;
            var index = 2;
            while (await uow.Role.GetAll().AnyAsync(r => r.NormalizedName == name.ToUpper(), ct))
            {
                name = $"{baseName} {index}";
                index++;
            }

            var count = await uow.Role.GetAll().CountAsync(ct);
            var role = new AppRole
            {
                Id = Guid.NewGuid(),
                Name = name,
                NormalizedName = name.ToUpperInvariant(),
                Description = source.Description,
                Audience = source.Audience,
                Mark = CreateRoleHandler.Initials(name),
                Tint = count % 6 + 1,
                IsSystem = false,
                RequiresTwoFactor = source.RequiresTwoFactor,
            };
            uow.Role.Add(role);
            uow.RolePermission.AddRange(source.Permissions.Select(p => new RolePermission { Id = Guid.NewGuid(), RoleId = role.Id, PermissionCode = p.PermissionCode, Scope = p.Scope }));
            await uow.SaveChangesAsync(ct);
            response.Ok(new CreateRoleResponse { Id = role.Id });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "DuplicateRoleHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
