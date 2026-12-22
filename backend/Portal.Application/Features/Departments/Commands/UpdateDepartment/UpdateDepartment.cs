using Portal.Application.Common;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Commands.UpdateDepartment;

public record UpdateDepartmentCommand(Guid Id, string Name, string Code, string? Description, Guid? ParentId, Guid? HeadUserId, int? Version = null) : IRequest<BaseResponse>;

public class UpdateDepartmentValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentValidator()
    {
        RuleFor(x => x.Name).RequiredField().MaximumLength(100).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Code).CodeField();
        RuleFor(x => x.Description).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class UpdateDepartmentHandler(IUnitOfWork uow, IPermissionService permissions, ICurrentUser current, ILogger<UpdateDepartmentHandler> logger) : IRequestHandler<UpdateDepartmentCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateDepartmentCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var department = await uow.Department.GetAll().FirstOrDefaultAsync(d => d.Id == request.Id, ct);
            if (department is null)
            {
                response.NotFound(ErrorCode.DEPARTMENT_NOT_FOUND);
                return response;
            }

            RecordVersion.Ensure(department, request.Version);
            var name = request.Name.Trim();
            var code = DepartmentRules.NormalizeCode(request.Code);
            if (await uow.Department.GetAll().AnyAsync(d => d.Id != department.Id && d.Name.ToLower() == name.ToLower(), ct))
            {
                response.Conflict(ErrorCode.DEPARTMENT_NAME_EXISTS);
                return response;
            }
            if (await uow.Department.GetAll().AnyAsync(d => d.Id != department.Id && d.Code == code, ct))
            {
                response.Conflict(ErrorCode.DEPARTMENT_CODE_EXISTS);
                return response;
            }

            var oldPath = department.Path;
            var descendants = await uow.Department.GetAll().Where(d => d.Id != department.Id && d.Path.StartsWith(oldPath)).ToListAsync(ct);

            Department? parent = null;
            if (request.ParentId is { } parentId)
            {
                if (parentId == department.Id || descendants.Any(d => d.Id == parentId))
                {
                    response.BadRequest(ErrorCode.DEPARTMENT_CYCLE);
                    return response;
                }
                parent = await uow.Department.GetAll().AsNoTracking().FirstOrDefaultAsync(d => d.Id == parentId, ct);
                if (parent is null)
                {
                    response.BadRequest(ErrorCode.DEPARTMENT_NOT_FOUND);
                    return response;
                }
            }

            var newPath = DepartmentRules.BuildPath(parent?.Path, code);
            var ownDepth = DepartmentRules.Depth(oldPath);
            var deepest = descendants.Count == 0 ? ownDepth : descendants.Max(d => DepartmentRules.Depth(d.Path));
            if (DepartmentRules.Depth(newPath) + (deepest - ownDepth) > DepartmentRules.MaxDepth)
            {
                response.BadRequest(ErrorCode.DEPARTMENT_TOO_DEEP);
                return response;
            }

            if (request.HeadUserId != department.HeadUserId)
            {
                var userId = current.UserId;
                if (userId is null || !await permissions.HasAsync(userId.Value, Perms.DepartmentsAssignHead, ct))
                {
                    response.Forbidden(ErrorCode.FORBIDDEN);
                    return response;
                }
                if (request.HeadUserId is { } headId)
                {
                    var isMember = await uow.User.GetAll().AnyAsync(u => u.Id == headId && u.Department != null && u.Department.Path.StartsWith(oldPath), ct);
                    if (!isMember)
                    {
                        response.BadRequest(ErrorCode.DEPARTMENT_HEAD_NOT_MEMBER);
                        return response;
                    }
                }
            }

            foreach (var child in descendants)
            {
                child.Path = newPath + child.Path[oldPath.Length..];
            }
            department.Name = name;
            department.Code = code;
            department.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            department.ParentId = parent?.Id;
            department.Path = newPath;
            department.HeadUserId = request.HeadUserId;
            await uow.SaveChangesAsync(ct);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateDepartmentHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
