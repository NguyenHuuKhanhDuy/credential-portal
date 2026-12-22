using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Queries.GetDepartmentMembers;

public record GetDepartmentMembersQuery(Guid DepartmentId, string? Search, bool IncludeChildren = true) : PagingRequest, IRequest<BasePagingResponse<DepartmentMemberDto>>;

public class DepartmentMemberDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public Guid? DepartmentId { get; set; }
    public string? Department { get; set; }
    public bool IsHead { get; set; }
    public UserStatus Status { get; set; }
}

public class GetDepartmentMembersHandler(IUnitOfWork uow, ILogger<GetDepartmentMembersHandler> logger) : IRequestHandler<GetDepartmentMembersQuery, BasePagingResponse<DepartmentMemberDto>>
{
    public async Task<BasePagingResponse<DepartmentMemberDto>> Handle(GetDepartmentMembersQuery request, CancellationToken ct)
    {
        var response = new BasePagingResponse<DepartmentMemberDto>();
        try
        {
            var department = await uow.Department.GetAll().AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct);
            if (department is null)
            {
                response.NotFound(ErrorCode.DEPARTMENT_NOT_FOUND);
                return response;
            }

            var users = uow.User.GetAll().AsNoTracking();
            if (request.IncludeChildren)
            {
                var path = department.Path;
                users = users.Where(u => u.Department != null && u.Department.Path.StartsWith(path));
            }
            else
            {
                users = users.Where(u => u.DepartmentId == department.Id);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var s = request.Search.Trim().ToLower();
                users = users.Where(u => u.FullName.ToLower().Contains(s) || u.Email!.ToLower().Contains(s));
            }

            var headId = department.HeadUserId;
            var page = await users.OrderBy(u => u.FullName)
                .Select(u => new DepartmentMemberDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email!,
                    DepartmentId = u.DepartmentId,
                    Department = u.Department != null ? u.Department.Name : null,
                    IsHead = u.Id == headId,
                    Status = u.Status,
                })
                .ToListAsPageAsync(request.Page, request.Limit, ct);

            var ids = page.Data.Select(m => m.Id).ToList();
            var roleRows = await (from ur in uow.UserRoles
                                  join r in uow.Role.GetAll().AsNoTracking() on ur.RoleId equals r.Id
                                  where ids.Contains(ur.UserId)
                                  orderby r.Name
                                  select new { ur.UserId, r.Name }).ToListAsync(ct);
            foreach (var member in page.Data)
            {
                member.Roles = roleRows.Where(r => r.UserId == member.Id).Select(r => r.Name).ToList();
            }

            response.Ok(page.Data);
            response.WithPaging(page.Paging);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetDepartmentMembersHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
