using Portal.Application.Common.Services;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Roles.Queries.GetRole;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Roles.Commands.CreateRole;

public record CreateRoleCommand(string Name, string? Description, List<RolePermissionDto> Permissions, Guid? CopyFromRoleId, string? Audience = null) : IRequest<BaseResponse<CreateRoleResponse>>;

public class CreateRoleResponse { public Guid Id { get; set; } }

public class CreateRoleValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleValidator()
    {
        RuleFor(x => x.Name).RequiredField().MaximumLength(40).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Description).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public static class RolePermissionMapper
{
    public static ErrorCode? Validate(PermissionCatalog catalog, IEnumerable<RolePermissionDto> items)
    {
        foreach (var i in items)
        {
            var def = catalog.Find(i.Code);
            if (def is null)
            {
                return ErrorCode.PERMISSION_UNKNOWN;
            }
            if (i.Scope is null)
            {
                continue;
            }
            if (!def.SupportsScope || !Enum.TryParse<PermissionScope>(i.Scope, true, out var s) || s > def.MaxScope)
            {
                return ErrorCode.SCOPE_NOT_SUPPORTED;
            }
        }
        return null;
    }

    /// <summary>Staff-only roles cannot hold permissions of the administration group; those are dropped.</summary>
    public static List<RolePermissionDto> WithoutAdminPermissions(PermissionCatalog catalog, IEnumerable<RolePermissionDto> items)
    {
        var adminCodes = catalog.Groups
            .Where(g => g.Key == AdminGroupKey)
            .SelectMany(g => g.Permissions)
            .Select(p => p.Code)
            .ToHashSet();
        return items.Where(i => !adminCodes.Contains(i.Code)).ToList();
    }

    public const string AdminGroupKey = "admin";

    public static List<RolePermission> ToEntities(Guid roleId, PermissionCatalog catalog, IEnumerable<RolePermissionDto> items)
    {
        return items.GroupBy(i => i.Code).Select(g => g.First()).Select(i =>
            {
                var def = catalog.Find(i.Code)!;
                PermissionScope? scope = def.SupportsScope ? (Enum.TryParse<PermissionScope>(i.Scope, true, out var s) ? s : PermissionScope.Own) : null;
                return new RolePermission { Id = Guid.NewGuid(), RoleId = roleId, PermissionCode = i.Code, Scope = scope };
            }).ToList();
    }
}

public class CreateRoleHandler(IUnitOfWork uow, PermissionCatalog catalog, ILogger<CreateRoleHandler> logger, GrantGuard grant) : IRequestHandler<CreateRoleCommand, BaseResponse<CreateRoleResponse>>
{
    public async Task<BaseResponse<CreateRoleResponse>> Handle(CreateRoleCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<CreateRoleResponse>();
        try
        {
            var name = request.Name.Trim();
            if (await uow.Role.GetAll().AnyAsync(r => r.NormalizedName == name.ToUpper(), ct))
            {
                response.Conflict(ErrorCode.ROLE_NAME_EXISTS);
                return response;
            }

            var permissions = request.Permissions ?? [];
            if (request.CopyFromRoleId is { } src)
            {
                var copied = await uow.RolePermission.GetAll().AsNoTracking().Where(p => p.RoleId == src).ToListAsync(ct);
                permissions = copied.Select(c => new RolePermissionDto(c.PermissionCode, c.Scope?.ToString().ToLowerInvariant())).ToList();
            }
            if (RolePermissionMapper.Validate(catalog, permissions) is { } err)
            {
                response.BadRequest(err);
                return response;
            }

            var audience = RoleAudience.Normalize(request.Audience);
            if (audience == RoleAudience.Staff)
            {
                permissions = RolePermissionMapper.WithoutAdminPermissions(catalog, permissions);
            }

            if (!await grant.CoversAsync(RolePermissionMapper.ToEntities(Guid.Empty, catalog, permissions).Select(p => (p.PermissionCode, p.Scope)), ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            var count = await uow.Role.GetAll().CountAsync(ct);
            var role = new AppRole
            {
                Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToUpperInvariant(), Description = request.Description?.Trim(),
                Audience = audience, Mark = Initials(name), Tint = count % 6 + 1, IsSystem = false,
            };
            uow.Role.Add(role);
            uow.RolePermission.AddRange(RolePermissionMapper.ToEntities(role.Id, catalog, permissions));
            await uow.SaveChangesAsync(ct);
            response.Ok(new CreateRoleResponse { Id = role.Id });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "CreateRoleHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}" : name[..Math.Min(2, name.Length)].ToUpperInvariant();
    }
}
