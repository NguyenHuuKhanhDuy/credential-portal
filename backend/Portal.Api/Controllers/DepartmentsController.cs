using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.Departments.Commands.CreateDepartment;
using Portal.Application.Features.Departments.Commands.DeleteDepartment;
using Portal.Application.Features.Departments.Commands.MoveDepartmentMembers;
using Portal.Application.Features.Departments.Commands.UpdateDepartment;
using Portal.Application.Features.Departments.Queries.ExportDepartments;
using Portal.Application.Features.Departments.Queries.GetDepartment;
using Portal.Application.Features.Departments.Queries.GetDepartmentMembers;
using Portal.Application.Features.Departments.Queries.GetDepartmentTree;
using Portal.Application.Features.Departments.Queries.ListDepartments;
using Portal.Application.Permissions;

namespace Portal.Api.Controllers;

[Route("api/departments")]
[Tags("Departments")]
public class DepartmentsController(IMediator mediator) : ApiControllerBase(mediator)
{
    /// <summary>Flat list used by pickers (user forms, filters).</summary>
    [HttpGet, Authorize]
    public async Task<ActionResult<ApiEnvelope<List<DepartmentDto>>>> List(CancellationToken ct)
    {
        var response = await Mediator.Send(new ListDepartmentsQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("tree"), RequirePermission(Perms.DepartmentsView)]
    public async Task<ActionResult<ApiEnvelope<DepartmentTreeResponse>>> Tree(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetDepartmentTreeQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("export"), RequirePermission(Perms.DepartmentsView)]
    [ProducesResponseType(typeof(FileContentResult), 200, "text/csv")]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        var res = await Mediator.Send(new ExportDepartmentsQuery(), ct);
        return res.Success && res.Data is not null ? this.ToCsv(res.Data) : res.BuildObjectResult();
    }

    [HttpGet("{id:guid}"), RequirePermission(Perms.DepartmentsView)]
    public async Task<ActionResult<ApiEnvelope<DepartmentDetail>>> Get(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetDepartmentQuery(id), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}/members"), RequirePermission(Perms.DepartmentsView)]
    public async Task<ActionResult<ApiPagedEnvelope<DepartmentMemberDto>>> Members(Guid id, [FromQuery] string? search, [FromQuery] bool includeChildren = true, [FromQuery] PagingRequest? paging = null, CancellationToken ct = default)
    {
        var query = new GetDepartmentMembersQuery(id, search, includeChildren)
        {
            Page = paging?.Page ?? 1,
            Limit = paging?.Limit ?? 20,
        };
        var response = await Mediator.Send(query, ct);
        return response.BuildObjectResult();
    }

    [HttpPost, RequirePermission(Perms.DepartmentsManage)]
    public async Task<ActionResult<ApiEnvelope<CreateDepartmentResponse>>> Create(CreateDepartmentCommand command, CancellationToken ct)
    {
        var response = await Mediator.Send(command, ct);
        return response.BuildObjectResult();
    }

    [HttpPut("{id:guid}"), RequirePermission(Perms.DepartmentsManage)]
    public async Task<ActionResult<ApiEnvelope>> Update(Guid id, UpdateDepartmentBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new UpdateDepartmentCommand(id, body.Name, body.Code, body.Description, body.ParentId, body.HeadUserId, body.Version), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/move-members"), RequirePermission(Perms.DepartmentsManage)]
    public async Task<ActionResult<ApiEnvelope<MoveDepartmentMembersResponse>>> MoveMembers(Guid id, MoveMembersBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new MoveDepartmentMembersCommand(id, body.UserIds, body.HeadReplacements), ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("{id:guid}"), RequirePermission(Perms.DepartmentsManage)]
    public async Task<ActionResult<ApiEnvelope>> Delete(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new DeleteDepartmentCommand(id), ct);
        return response.BuildObjectResult();
    }

    public record UpdateDepartmentBody(string Name, string Code, string? Description, Guid? ParentId, Guid? HeadUserId, int? Version = null);

    public record MoveMembersBody(List<Guid> UserIds, List<HeadReplacement>? HeadReplacements);
}
