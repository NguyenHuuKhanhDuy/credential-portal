using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.Roles.Commands.CreateRole;
using Portal.Application.Features.Roles.Commands.DeleteRole;
using Portal.Application.Features.Roles.Commands.SetDefaultRole;
using Portal.Application.Features.Roles.Commands.DuplicateRole;
using Portal.Application.Features.Roles.Commands.UpdateRole;
using Portal.Application.Features.Roles.Queries.GetPermissionCatalog;
using Portal.Application.Features.Roles.Queries.GetRole;
using Portal.Application.Features.Roles.Queries.GetRoleHistory;
using Portal.Application.Features.Roles.Queries.GetRoleMembers;
using Portal.Application.Features.Roles.Queries.ListRoles;
using Portal.Application.Permissions;

namespace Portal.Api.Controllers;

[Route("api/roles")]
[Tags("Roles")]
public class RolesController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet, RequirePermission(Perms.RolesView)]
    public async Task<ActionResult<ApiEnvelope<List<RoleListItem>>>> List(CancellationToken ct)
    {
        var response = await Mediator.Send(new ListRolesQuery(), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}"), RequirePermission(Perms.RolesView)]
    public async Task<ActionResult<ApiEnvelope<RoleDetail>>> Get(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetRoleQuery(id), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}/members"), RequirePermission(Perms.RolesView)]
    public async Task<ActionResult<ApiPagedEnvelope<RoleMemberDto>>> Members(Guid id, [FromQuery] PagingRequest paging, CancellationToken ct = default)
    {
        var response = await Mediator.Send(new GetRoleMembersQuery(id) { Page = paging.Page, Limit = paging.Limit }, ct);
        return response.BuildObjectResult();
    }

    [HttpPost, RequirePermission(Perms.RolesManage)]
    public async Task<ActionResult<ApiEnvelope<CreateRoleResponse>>> Create(CreateRoleCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/duplicate"), RequirePermission(Perms.RolesManage)]
    public async Task<ActionResult<ApiEnvelope<CreateRoleResponse>>> Duplicate(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new DuplicateRoleCommand(id), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}/history"), RequirePermission(Perms.RolesView)]
    public async Task<ActionResult<ApiPagedEnvelope<RoleHistoryItem>>> History(Guid id, [FromQuery] PagingRequest paging, CancellationToken ct = default)
    {
        var response = await Mediator.Send(new GetRoleHistoryQuery(id) { Page = paging.Page, Limit = paging.Limit }, ct);
        return response.BuildObjectResult();
    }

    [HttpPut("{id:guid}"), RequirePermission(Perms.RolesManage)]
    public async Task<ActionResult<ApiEnvelope>> Update(Guid id, [FromBody] UpdateRoleBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new UpdateRoleCommand(id, body.Name, body.Description, body.Permissions, body.Audience, body.Version), ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("{id:guid}"), RequirePermission(Perms.RolesManage)]
    public async Task<ActionResult<ApiEnvelope>> Delete(Guid id, [FromQuery] Guid? replacementRoleId, CancellationToken ct)
    {
        var response = await Mediator.Send(new DeleteRoleCommand(id, replacementRoleId), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/default"), RequirePermission(Perms.RolesManage)]
    public async Task<ActionResult<ApiEnvelope>> SetDefault(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new SetDefaultRoleCommand(id), ct);
        return response.BuildObjectResult();
    }

    public record UpdateRoleBody(string Name, string? Description, List<RolePermissionDto> Permissions, string? Audience = null, int? Version = null);
}

[Route("api/permissions")]
[Authorize]
[Tags("Roles")]
public class PermissionsController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet, RequirePermission(Perms.RolesView)]
    public async Task<ActionResult<ApiEnvelope<List<PermissionGroupDto>>>> Catalog(CancellationToken ct)
    {
        var response = await Mediator.Send(new GetPermissionCatalogQuery(), ct);
        return response.BuildObjectResult();
    }
}
