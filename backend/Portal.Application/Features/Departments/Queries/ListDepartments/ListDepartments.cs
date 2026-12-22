using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Queries.ListDepartments;

public record ListDepartmentsQuery : IRequest<BaseResponse<List<DepartmentDto>>>;
public record DepartmentDto(Guid Id, string Name);

public class ListDepartmentsHandler(IUnitOfWork uow, ILogger<ListDepartmentsHandler> logger) : IRequestHandler<ListDepartmentsQuery, BaseResponse<List<DepartmentDto>>>
{
    public async Task<BaseResponse<List<DepartmentDto>>> Handle(ListDepartmentsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<DepartmentDto>>();
        try
        {
            response.Ok(await uow.Department.GetAll().AsNoTracking().OrderBy(d => d.Name).Select(d => new DepartmentDto(d.Id, d.Name)).ToListAsync(ct));
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListDepartmentsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
