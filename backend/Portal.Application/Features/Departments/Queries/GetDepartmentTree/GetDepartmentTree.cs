using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Queries.GetDepartmentTree;

public record GetDepartmentTreeQuery : IRequest<BaseResponse<DepartmentTreeResponse>>;

public class DepartmentTreeResponse
{
    /// <summary>Departments in tree order (a parent is followed by its descendants).</summary>
    public List<DepartmentNode> Items { get; set; } = [];

    public int RootCount { get; set; }
    public int Total { get; set; }

    /// <summary>People without a department.</summary>
    public int Unplaced { get; set; }
}

public class DepartmentNode
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Depth { get; set; }
    public Guid? HeadId { get; set; }
    public string? HeadName { get; set; }

    /// <summary>Members of this department and every department below it.</summary>
    public int MemberCount { get; set; }

    public int DirectMemberCount { get; set; }
    public int ChildCount { get; set; }
}

public static class DepartmentTreeBuilder
{
    public static async Task<List<DepartmentNode>> BuildAsync(IUnitOfWork uow, CancellationToken ct)
    {
        var departments = await uow.Department.GetAll().AsNoTracking().OrderBy(d => d.Path).ToListAsync(ct);
        var direct = await uow.User.GetAll().AsNoTracking()
            .Where(u => u.DepartmentId != null)
            .GroupBy(u => u.DepartmentId!.Value)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, ct);
        var headIds = departments.Where(d => d.HeadUserId != null).Select(d => d.HeadUserId!.Value).Distinct().ToList();
        var heads = await uow.User.GetAll().AsNoTracking()
            .Where(u => headIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, ct);

        var nodes = new List<DepartmentNode>();
        foreach (var d in departments)
        {
            var node = new DepartmentNode
            {
                Id = d.Id,
                ParentId = d.ParentId,
                Name = d.Name,
                Code = d.Code,
                Depth = DepartmentRules.Depth(d.Path),
                HeadId = d.HeadUserId,
                DirectMemberCount = direct.GetValueOrDefault(d.Id),
                ChildCount = departments.Count(x => x.ParentId == d.Id),
                MemberCount = departments.Where(x => x.Path.StartsWith(d.Path)).Sum(x => direct.GetValueOrDefault(x.Id)),
            };
            if (d.HeadUserId is { } headId && heads.TryGetValue(headId, out var headName))
            {
                node.HeadName = headName;
            }
            nodes.Add(node);
        }
        return nodes;
    }
}

public class GetDepartmentTreeHandler(IUnitOfWork uow, ILogger<GetDepartmentTreeHandler> logger) : IRequestHandler<GetDepartmentTreeQuery, BaseResponse<DepartmentTreeResponse>>
{
    public async Task<BaseResponse<DepartmentTreeResponse>> Handle(GetDepartmentTreeQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<DepartmentTreeResponse>();
        try
        {
            var nodes = await DepartmentTreeBuilder.BuildAsync(uow, ct);
            var unplaced = await uow.User.GetAll().CountAsync(u => u.DepartmentId == null, ct);
            response.Ok(new DepartmentTreeResponse
            {
                Items = nodes,
                Total = nodes.Count,
                RootCount = nodes.Count(n => n.ParentId == null),
                Unplaced = unplaced,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetDepartmentTreeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
