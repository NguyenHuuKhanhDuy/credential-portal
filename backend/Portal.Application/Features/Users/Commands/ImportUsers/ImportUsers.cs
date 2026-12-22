using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Users.Commands.InviteBatch;
using Portal.Application.Features.Users.Commands.InviteUser;
using Portal.Application.Features.Users.Import;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.ImportUsers;

public static class ExistingUserPolicy
{
    public const string Skip = "skip";
    public const string Update = "update";
}

public record PreviewUserImportCommand(string Content) : IRequest<BaseResponse<UserImportPreview>>;

public record ImportUsersCommand(string Content, string Existing = ExistingUserPolicy.Skip) : IRequest<BaseResponse<ImportUsersResponse>>;

public class UserImportPreview
{
    public int TotalRows { get; set; }
    public int ToInvite { get; set; }
    public int Invalid { get; set; }
    public int Existing { get; set; }
    public List<ImportRowDto> Rows { get; set; } = [];
}

public class ImportUsersResponse
{
    public int Invited { get; set; }
    public int Updated { get; set; }
    public int SkippedInvalid { get; set; }
    public int SkippedExisting { get; set; }
}

public class PreviewUserImportValidator : AbstractValidator<PreviewUserImportCommand>
{
    public PreviewUserImportValidator()
    {
        RuleFor(x => x.Content).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x.Content).MaximumLength(2_000_000).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class ImportUsersValidator : AbstractValidator<ImportUsersCommand>
{
    public ImportUsersValidator()
    {
        RuleFor(x => x.Content).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x.Content).MaximumLength(2_000_000).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Existing).Must(e => e is ExistingUserPolicy.Skip or ExistingUserPolicy.Update).WithMessage(ErrorCode.FIELD_INVALID.ToString());
    }
}

public class PreviewUserImportHandler(IUnitOfWork uow, UserManager<AppUser> users, ILogger<PreviewUserImportHandler> logger, GrantGuard grant) : IRequestHandler<PreviewUserImportCommand, BaseResponse<UserImportPreview>>
{
    public async Task<BaseResponse<UserImportPreview>> Handle(PreviewUserImportCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<UserImportPreview>();
        try
        {
            var parsed = await UserImport.EvaluateAsync(request.Content, uow, users, ct, await grant.ImportLimitsAsync(ct));
            if (parsed.Failure is { } failure)
            {
                response.BadRequest(failure);
                return response;
            }

            response.Ok(new UserImportPreview
            {
                TotalRows = parsed.Rows.Count,
                ToInvite = parsed.Rows.Count(r => r.Status == ImportStatus.Ready),
                Invalid = parsed.Rows.Count(r => r.Status == ImportStatus.Invalid),
                Existing = parsed.Rows.Count(r => r.Status == ImportStatus.Exists),
                Rows = parsed.Rows,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "PreviewUserImportHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

/// <summary>The preview is never trusted: the file is checked again here before anything is created.</summary>
public class ImportUsersHandler(
    IUnitOfWork uow,
    UserManager<AppUser> users,
    IMediator mediator,
    ICurrentUser current,
    IPermissionService permissions,
    AdminGuard guard,
    IPermissionVersionService versions,
    IAuditWriter audit,
    ILogger<ImportUsersHandler> logger, GrantGuard grant) : IRequestHandler<ImportUsersCommand, BaseResponse<ImportUsersResponse>>
{
    public async Task<BaseResponse<ImportUsersResponse>> Handle(ImportUsersCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<ImportUsersResponse>();
        try
        {
            var update = request.Existing == ExistingUserPolicy.Update;
            if (update)
            {
                var me = current.UserId;
                var allowed = me is { } id && await permissions.HasAsync(id, Perms.UsersEdit, ct) && await permissions.HasAsync(id, Perms.UsersAssignRole, ct);
                if (!allowed)
                {
                    response.Forbidden(ErrorCode.FORBIDDEN);
                    return response;
                }
            }

            var parsed = await UserImport.EvaluateAsync(request.Content, uow, users, ct, await grant.ImportLimitsAsync(ct));
            if (parsed.Failure is { } failure)
            {
                response.BadRequest(failure);
                return response;
            }

            var roles = await uow.Role.GetAll().AsNoTracking().Where(r => !r.IsSystem).Select(r => new { r.Id, r.Name }).ToListAsync(ct);
            var roleByKey = roles.GroupBy(r => UserImport.Fold(r.Name!)).ToDictionary(g => g.Key, g => g.First().Id);
            var departments = await uow.Department.GetAll().AsNoTracking().Select(d => new { d.Id, d.Code }).ToListAsync(ct);
            var departmentByCode = departments.ToDictionary(d => d.Code.ToUpperInvariant(), d => d.Id);

            var result = new ImportUsersResponse
            {
                SkippedInvalid = parsed.Rows.Count(r => r.Status == ImportStatus.Invalid),
            };

            foreach (var row in parsed.Rows)
            {
                if (row.Status == ImportStatus.Invalid)
                {
                    continue;
                }
                
                Guid? departmentId = departmentByCode.TryGetValue(row.Department.ToUpperInvariant(), out var dep) ? dep : null;
                Guid? roleId = roleByKey.TryGetValue(UserImport.Fold(row.Role), out var rl) ? rl : null;

                if (row.Status == ImportStatus.Ready)
                {
                    var roleIds = roleId is { } r ? new List<Guid> { r } : new List<Guid>();
                    var invited = await mediator.Send(new InviteUserCommand(row.Email, row.FullName, departmentId, roleIds), ct);
                    if (invited.Success)
                    {
                        result.Invited += 1;
                    }
                    else
                    {
                        result.SkippedInvalid += 1;
                    }
                    continue;
                }

                if (row.Status != ImportStatus.Exists)
                {
                    continue;
                }

                if (!update || row.Errors.Count > 0 || !await TryUpdateAsync(row, roleId, departmentId, ct))
                {
                    result.SkippedExisting += 1;
                    continue;
                }
                result.Updated += 1;
            }

            await audit.WriteAsync(AuditAction.Create, "User", null, "users_imported", new { result.Invited, result.Updated, result.SkippedInvalid, result.SkippedExisting }, ct: ct);
            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ImportUsersHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    /// <summary>Applies role, department and job title from the file. Administrators are never changed by an import.</summary>
    private async Task<bool> TryUpdateAsync(ImportRowDto row, Guid? roleId, Guid? departmentId, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(row.Email);
        if (user is null || await guard.IsAdminAsync(user.Id, ct))
        {
            return false;
        }

        if (!await grant.CanManageUserAsync(user.Id, ct))
        {
            return false;
        }
        // Nobody changes their own role, by file either.
        if (user.Id == current.UserId)
        {
            roleId = null;
        }
        if (roleId is { } wanted && !await grant.CanGrantRolesAsync([wanted], ct))
        {
            return false;
        }
        if (departmentId is not null && !await grant.CanPlaceInDepartmentAsync(departmentId, user.DepartmentId, ct))
        {
            return false;
        }

        if (departmentId is not null)
        {
            user.DepartmentId = departmentId;
        }
        if (row.JobTitle.Length > 0)
        {
            user.JobTitle = row.JobTitle;
        }
        if (roleId is { } newRole)
        {
            var links = await uow.UserRoles.Where(ur => ur.UserId == user.Id).ToListAsync(ct);
            uow.RemoveUserRoles(links);
            uow.AddUserRole(user.Id, newRole);
        }
        await uow.SaveChangesAsync(ct);
        if (roleId is not null)
        {
            await versions.BumpAsync([user.Id], ct);
        }
        return true;
    }
}
