using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Portal.Application.Features.Users.Commands.BulkUserAction;
using Portal.Application.Features.Users.Commands.CancelEmailChange;
using Portal.Application.Features.Users.Commands.ResendEmailChange;
using Portal.Application.Features.Users.Commands.ChangeUserRoles;
using Portal.Application.Features.Users.Commands.ImportUsers;
using Portal.Application.Features.Users.Commands.InviteBatch;
using Portal.Application.Features.Users.Commands.InviteUser;
using Portal.Application.Features.Users.Commands.ResendInvite;
using Portal.Application.Features.Users.Commands.ResetCredentials;
using Portal.Application.Features.Users.Commands.RevokeInvite;
using Portal.Application.Features.Users.Commands.RevokeUserSessions;
using Portal.Application.Features.Users.Commands.UpdateUser;
using Portal.Application.Features.Users.Commands.SetUsersLocked;
using Portal.Application.Features.Users.Queries.ExportUsers;
using Portal.Application.Features.Audit.Queries.ListAuditLogs;
using Portal.Application.Features.Users.Queries.GetUser;
using Portal.Application.Features.Users.Queries.GetUserActivity;
using Portal.Application.Features.Users.Queries.GetUserDetail;
using Portal.Application.Features.Users.Queries.GetUserSecurity;
using Portal.Application.Features.Users.Queries.ListUsers;
using Portal.Application.Permissions;

namespace Portal.Api.Controllers;

[Route("api/users")]
[Tags("Users")]
public class UsersController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet, RequirePermission(Perms.UsersView)]
    public async Task<ActionResult<ApiPagedEnvelope<UserListItem>>> List([FromQuery] ListUsersQuery query, CancellationToken ct)
    {
        var response = await Mediator.Send(query, ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}"), RequirePermission(Perms.UsersView)]
    public async Task<ActionResult<ApiEnvelope<UserListItem>>> Get(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetUserQuery(id), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("export"), RequirePermission(Perms.UsersExport)]
    [ProducesResponseType(typeof(FileContentResult), 200, "text/csv")]
    public async Task<IActionResult> Export(ExportUsersQuery query, CancellationToken ct)
    {
        var res = await Mediator.Send(query, ct);
        if (res.Success && res.Data?.File is not null)
        {
            return this.ToCsv(res.Data.File);
        }
        return res.BuildObjectResult();
    }

    [HttpPost("invite"), RequirePermission(Perms.UsersInvite)]
    public async Task<ActionResult<ApiEnvelope<InviteUserResponse>>> Invite(InviteUserCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/resend-invite"), RequirePermission(Perms.UsersInvite)]
    public async Task<ActionResult<ApiEnvelope>> ResendInvite(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new ResendInviteCommand(id), ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("{id:guid}/invitation"), RequirePermission(Perms.UsersInvite)]
    public async Task<ActionResult<ApiEnvelope>> RevokeInvite(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new RevokeInviteCommand(id), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}/detail"), RequirePermission(Perms.UsersView)]
    public async Task<ActionResult<ApiEnvelope<UserDetail>>> Detail(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetUserDetailQuery(id), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}/security"), RequirePermission(Perms.UsersView)]
    public async Task<ActionResult<ApiEnvelope<UserSecurity>>> Security(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new GetUserSecurityQuery(id), ct);
        return response.BuildObjectResult();
    }

    [HttpGet("{id:guid}/activity"), RequirePermission(Perms.UsersView)]
    public async Task<ActionResult<ApiPagedEnvelope<AuditLogDto>>> Activity(Guid id, [FromQuery] PagingRequest paging, CancellationToken ct = default)
    {
        var response = await Mediator.Send(new GetUserActivityQuery(id) { Page = paging.Page, Limit = paging.Limit }, ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("{id:guid}/sessions"), RequirePermission(Perms.UsersResetCredentials)]
    public async Task<ActionResult<ApiEnvelope>> RevokeAllSessions(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new RevokeUserSessionsCommand(id, null), ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("{id:guid}/sessions/{sessionId:guid}"), RequirePermission(Perms.UsersResetCredentials)]
    public async Task<ActionResult<ApiEnvelope>> RevokeSession(Guid id, Guid sessionId, CancellationToken ct)
    {
        var response = await Mediator.Send(new RevokeUserSessionsCommand(id, sessionId), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("invite-batch"), RequirePermission(Perms.UsersInvite)]
    public async Task<ActionResult<ApiEnvelope<InviteBatchResponse>>> InviteBatch(InviteBatchCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPost("import/preview"), RequirePermission(Perms.UsersInvite)]
    public async Task<ActionResult<ApiEnvelope<UserImportPreview>>> ImportPreview([FromBody] ImportBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new PreviewUserImportCommand(body.Content), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("import"), RequirePermission(Perms.UsersInvite)]
    public async Task<ActionResult<ApiEnvelope<ImportUsersResponse>>> Import([FromBody] ImportBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new ImportUsersCommand(body.Content, body.Existing ?? ExistingUserPolicy.Skip), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("lock"), RequirePermission(Perms.UsersLock)]
    public async Task<ActionResult<ApiEnvelope<SetUsersLockedResult>>> SetLocked(SetUsersLockedCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPut("{id:guid}"), RequirePermission(Perms.UsersEdit)]
    public async Task<ActionResult<ApiEnvelope>> Update(Guid id, [FromBody] UpdateUserBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new UpdateUserCommand(id, body.FullName, body.JobTitle, body.DepartmentId, body.PhoneNumber, body.Email, body.Version), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/email-change/resend"), RequirePermission(Perms.UsersEdit)]
    public async Task<ActionResult<ApiEnvelope>> ResendEmailChange(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new ResendEmailChangeCommand(id), ct);
        return response.BuildObjectResult();
    }

    [HttpDelete("{id:guid}/email-change"), RequirePermission(Perms.UsersEdit)]
    public async Task<ActionResult<ApiEnvelope>> CancelEmailChange(Guid id, CancellationToken ct)
    {
        var response = await Mediator.Send(new CancelEmailChangeCommand(id), ct);
        return response.BuildObjectResult();
    }

    [HttpPost("{id:guid}/reset-credentials"), RequirePermission(Perms.UsersResetCredentials)]
    public async Task<ActionResult<ApiEnvelope>> ResetCredentials(Guid id, [FromBody] ResetCredentialsBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new ResetCredentialsCommand(id, body.ResetPassword, body.ResetTwoFactor), ct);
        return response.BuildObjectResult();
    }

    // Each bulk action needs a different permission, which the handler checks; the endpoint itself only requires a signed-in user.
    [HttpPost("bulk"), Authorize]
    public async Task<ActionResult<ApiEnvelope<BulkUserActionResponse>>> Bulk(BulkUserActionCommand c, CancellationToken ct)
    {
        var response = await Mediator.Send(c, ct);
        return response.BuildObjectResult();
    }

    [HttpPut("{id:guid}/roles"), RequirePermission(Perms.UsersAssignRole)]
    public async Task<ActionResult<ApiEnvelope>> ChangeRoles(Guid id, [FromBody] ChangeRolesBody body, CancellationToken ct)
    {
        var response = await Mediator.Send(new ChangeUserRolesCommand(id, body.RoleIds, body.Version), ct);
        return response.BuildObjectResult();
    }

    public record ChangeRolesBody(List<Guid> RoleIds, int? Version = null);

    public record UpdateUserBody(string FullName, string? JobTitle, Guid? DepartmentId, string? PhoneNumber = null, string? Email = null, int? Version = null);

    public record ImportBody(string Content, string? Existing = null);

    public record ResetCredentialsBody(bool ResetPassword, bool ResetTwoFactor);
}
