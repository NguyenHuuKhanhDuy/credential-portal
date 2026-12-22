using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Services;

/// <summary>
/// Which links a person may see or act on. The data scope of the permission is applied to the creator of the link,
/// using the department the creator is in now.
/// </summary>
public class CredentialAccess(IUnitOfWork uow, UserScope scope, IPermissionService permissions)
{
    public static string ViewPermission(CredentialLinkKind kind)
    {
        return kind == CredentialLinkKind.Request ? Perms.CredentialRequestsView : Perms.CredentialSharesView;
    }

    public static string RevealPermission(CredentialLinkKind kind)
    {
        return kind == CredentialLinkKind.Request ? Perms.CredentialRequestsReveal : Perms.CredentialSharesReveal;
    }

    public static string ManagePermission(CredentialLinkKind kind)
    {
        return kind == CredentialLinkKind.Request ? Perms.CredentialRequestsManage : Perms.CredentialSharesManage;
    }

    /// <summary>The links of one kind inside the person's scope for the given permission; nothing without it.</summary>
    public async Task<IQueryable<CredentialLink>> QueryAsync(CredentialLinkKind kind, string permission, Guid? userId, CancellationToken ct)
    {
        var users = await scope.ApplyAsync(uow.User.GetAll(), permission, userId, ct);
        return uow.CredentialLink.GetAll().Where(l => l.Kind == kind && users.Any(u => u.Id == l.CreatedById));
    }

    public async Task<bool> AllowsAsync(CredentialLink link, string permission, Guid? userId, CancellationToken ct)
    {
        var query = await QueryAsync(link.Kind, permission, userId, ct);
        return await query.AnyAsync(l => l.Id == link.Id, ct);
    }

    public async Task<bool> HasAnyAsync(Guid? userId, CancellationToken ct, params string[] codes)
    {
        if (userId is null)
        {
            return false;
        }
        foreach (var code in codes)
        {
            if (await permissions.HasAsync(userId.Value, code, ct))
            {
                return true;
            }
        }
        return false;
    }

    public async Task<bool> CanViewAsync(Guid linkId, Guid userId, CancellationToken ct)
    {
        var link = await uow.CredentialLink.GetAll().AsNoTracking().FirstOrDefaultAsync(l => l.Id == linkId, ct);
        if (link is null)
        {
            return false;
        }
        var permission = ViewPermission(link.Kind);
        if (!await permissions.HasAsync(userId, permission, ct))
        {
            return false;
        }
        return await AllowsAsync(link, permission, userId, ct);
    }
}
