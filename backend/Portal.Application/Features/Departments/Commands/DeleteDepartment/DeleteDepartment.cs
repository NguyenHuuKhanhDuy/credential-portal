using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Commands.DeleteDepartment;

public record DeleteDepartmentCommand(Guid Id) : IRequest<BaseResponse>;

public class DeleteDepartmentHandler(IUnitOfWork uow, IAuditWriter audit, ILogger<DeleteDepartmentHandler> logger) : IRequestHandler<DeleteDepartmentCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(DeleteDepartmentCommand request, CancellationToken ct)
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

            var members = await uow.User.GetAll().CountAsync(u => u.DepartmentId == department.Id, ct);
            var children = await uow.Department.GetAll().CountAsync(d => d.ParentId == department.Id, ct);
            if (members > 0 || children > 0)
            {
                response.Conflict(ErrorCode.DEPARTMENT_NOT_EMPTY);
                return response;
            }

            var name = department.Name;
            uow.Department.Remove(department);
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Delete, "Department", request.Id.ToString(), "department_deleted", new { name }, ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "DeleteDepartmentHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
