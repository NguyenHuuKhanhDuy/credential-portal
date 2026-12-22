using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Departments.Queries.GetDepartmentTree;
using Portal.Application.Features.Users.Queries.ExportUsers;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Queries.ExportDepartments;

public record ExportDepartmentsQuery : IRequest<BaseResponse<CsvFile>>;

public class ExportDepartmentsHandler(IUnitOfWork uow, IAuditWriter audit, ILogger<ExportDepartmentsHandler> logger, TimeProvider time) : IRequestHandler<ExportDepartmentsQuery, BaseResponse<CsvFile>>
{
    public async Task<BaseResponse<CsvFile>> Handle(ExportDepartmentsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<CsvFile>();
        try
        {
            var nodes = await DepartmentTreeBuilder.BuildAsync(uow, ct);
            var names = nodes.ToDictionary(n => n.Id, n => n.Code);
            var rows = new List<string[]> { new[] { "Mã", "Tên phòng ban", "Cấp", "Phòng cha", "Trưởng phòng", "Thành viên", "Thành viên trực tiếp", "Phòng con" } };
            rows.AddRange(nodes.Select(n => new[]
            {
                n.Code,
                n.Name,
                n.Depth.ToString(),
                n.ParentId is { } parentId && names.TryGetValue(parentId, out var parentCode) ? parentCode : "",
                n.HeadName ?? "",
                n.MemberCount.ToString(),
                n.DirectMemberCount.ToString(),
                n.ChildCount.ToString(),
            }));
            await audit.WriteAsync(AuditAction.Export, "Department", null, "export_departments", new { count = nodes.Count }, ct: ct);
            response.Ok(new CsvFile { FileName = $"departments-{time.GetUtcNow().UtcDateTime:yyyyMMdd-HHmm}.csv", Content = Csv.Build(rows) });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ExportDepartmentsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
