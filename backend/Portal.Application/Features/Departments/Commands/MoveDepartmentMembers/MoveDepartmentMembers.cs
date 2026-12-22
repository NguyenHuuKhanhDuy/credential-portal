using Portal.Application.Common.Services;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Commands.MoveDepartmentMembers;

/// <summary>The head a department gets when its current head moves out; a null UserId leaves the position empty.</summary>
public record HeadReplacement(Guid DepartmentId, Guid? UserId);

public record MoveDepartmentMembersCommand(Guid TargetDepartmentId, List<Guid> UserIds, List<HeadReplacement>? HeadReplacements = null) : IRequest<BaseResponse<MoveDepartmentMembersResponse>>;

public class MoveDepartmentMembersResponse
{
    public int Moved { get; set; }
}

public class MoveDepartmentMembersHandler(IUnitOfWork uow, IAuditWriter audit, IPermissionService permissions, ICurrentUser current, ILogger<MoveDepartmentMembersHandler> logger, GrantGuard grant) : IRequestHandler<MoveDepartmentMembersCommand, BaseResponse<MoveDepartmentMembersResponse>>
{
    public async Task<BaseResponse<MoveDepartmentMembersResponse>> Handle(MoveDepartmentMembersCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<MoveDepartmentMembersResponse>();
        try
        {
            var ids = request.UserIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                response.BadRequest(ErrorCode.DEPARTMENT_MEMBERS_REQUIRED);
                return response;
            }

            var target = await uow.Department.GetAll().AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.TargetDepartmentId, ct);
            if (target is null)
            {
                response.BadRequest(ErrorCode.DEPARTMENT_NOT_FOUND);
                return response;
            }

            var users = await uow.User.GetAll().Where(u => ids.Contains(u.Id)).ToListAsync(ct);
            if (users.Count != ids.Count)
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }

            var previous = users.Select(u => u.DepartmentId).Where(d => d != null).Select(d => d!.Value).Distinct().ToList();
            var movedUsers = users.Where(u => u.DepartmentId != target.Id).ToList();
            var movedIds = movedUsers.Select(u => u.Id).ToList();

            // Moving yourself changes what a department-limited permission reaches.
            if (movedUsers.Any(u => u.Id == current.UserId) && !await grant.CanPlaceInDepartmentAsync(target.Id, null, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            // A department whose head moves to another department (a sub-department included) needs an explicit decision: a new head or an empty position.
            var leaving = await uow.Department.GetAll()
                .Where(d => d.HeadUserId != null && movedIds.Contains(d.HeadUserId.Value) && d.Id != target.Id)
                .ToListAsync(ct);
            var replacements = request.HeadReplacements ?? new List<HeadReplacement>();
            foreach (var department in leaving)
            {
                var decision = replacements.FirstOrDefault(r => r.DepartmentId == department.Id);
                if (decision is null)
                {
                    response.BadRequest(ErrorCode.DEPARTMENT_HEAD_REPLACEMENT_REQUIRED);
                    return response;
                }

                if (decision.UserId is { } newHeadId)
                {
                    var allowed = current.UserId is { } actor && await permissions.HasAsync(actor, Perms.DepartmentsAssignHead, ct);
                    if (!allowed)
                    {
                        response.Forbidden(ErrorCode.FORBIDDEN);
                        return response;
                    }

                    var isMember = !movedIds.Contains(newHeadId)
                        && await uow.User.GetAll().AnyAsync(u => u.Id == newHeadId && u.Department != null && u.Department.Path.StartsWith(department.Path), ct);
                    if (!isMember)
                    {
                        response.BadRequest(ErrorCode.DEPARTMENT_HEAD_NOT_MEMBER);
                        return response;
                    }
                }

                department.HeadUserId = decision.UserId;
            }

            foreach (var user in movedUsers)
            {
                user.DepartmentId = target.Id;
            }

            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Update, "Department", target.Id.ToString(), "department_members_moved", new { target = target.Name, count = movedUsers.Count, from = previous }, ct: ct);
            response.Ok(new MoveDepartmentMembersResponse { Moved = movedUsers.Count });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "MoveDepartmentMembersHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
