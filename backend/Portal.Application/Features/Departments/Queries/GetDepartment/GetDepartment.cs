using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Departments.Queries.GetDepartmentTree;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Queries.GetDepartment;

public record GetDepartmentQuery(Guid Id) : IRequest<BaseResponse<DepartmentDetail>>;

public class DepartmentDetail : DepartmentNode
{
    public int Version { get; set; }
    public string? VersionedBy { get; set; }
    public DateTime? VersionedAt { get; set; }
    public string? Description { get; set; }
    public string? ParentName { get; set; }
}

public class GetDepartmentHandler(IUnitOfWork uow, ILogger<GetDepartmentHandler> logger) : IRequestHandler<GetDepartmentQuery, BaseResponse<DepartmentDetail>>
{
    public async Task<BaseResponse<DepartmentDetail>> Handle(GetDepartmentQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<DepartmentDetail>();
        try
        {
            var nodes = await DepartmentTreeBuilder.BuildAsync(uow, ct);
            var node = nodes.FirstOrDefault(n => n.Id == request.Id);
            if (node is null)
            {
                response.NotFound(ErrorCode.DEPARTMENT_NOT_FOUND);
                return response;
            }

            var record = await uow.Department.GetAll().AsNoTracking().Where(d => d.Id == request.Id).Select(d => new { d.Description, d.Version, d.VersionedBy, d.VersionedAt }).FirstAsync(ct);
            response.Ok(new DepartmentDetail
            {
                Id = node.Id,
                ParentId = node.ParentId,
                Name = node.Name,
                Code = node.Code,
                Depth = node.Depth,
                HeadId = node.HeadId,
                HeadName = node.HeadName,
                MemberCount = node.MemberCount,
                DirectMemberCount = node.DirectMemberCount,
                ChildCount = node.ChildCount,
                Description = record.Description,
                Version = record.Version,
                VersionedBy = record.VersionedBy,
                VersionedAt = record.VersionedAt,
                ParentName = nodes.FirstOrDefault(n => n.Id == node.ParentId)?.Name,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetDepartmentHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
