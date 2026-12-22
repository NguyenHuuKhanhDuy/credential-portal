using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;

namespace Portal.Application.Features.Audit.Queries;

/// <summary>Resolves the display name of the entity an audit entry points at.</summary>
public static class AuditTargetNames
{
    public static async Task<Dictionary<(string Type, string Id), string>> ResolveAsync(IUnitOfWork uow, IEnumerable<(string Type, string? Id)> targets, CancellationToken ct)
    {
        var list = targets.ToList();
        var groups = new Dictionary<string, List<Guid>>();
        foreach (var (type, rawId) in list)
        {
            var kind = Kind(type);
            if (kind is null || !Guid.TryParse(rawId, out var id))
            {
                continue;
            }
            if (!groups.TryGetValue(kind, out var ids))
            {
                ids = [];
                groups[kind] = ids;
            }
            if (!ids.Contains(id))
            {
                ids.Add(id);
            }
        }

        var names = new Dictionary<(string Kind, Guid Id), string>();
        if (groups.TryGetValue("user", out var userIds))
        {
            var rows = await uow.User.GetAll().Where(u => userIds.Contains(u.Id)).Select(u => new { u.Id, u.FullName }).ToListAsync(ct);
            foreach (var row in rows)
            {
                names[("user", row.Id)] = row.FullName;
            }
        }
        if (groups.TryGetValue("role", out var roleIds))
        {
            var rows = await uow.Role.GetAll().Where(r => roleIds.Contains(r.Id)).Select(r => new { r.Id, r.Name }).ToListAsync(ct);
            foreach (var row in rows)
            {
                names[("role", row.Id)] = row.Name ?? string.Empty;
            }
        }
        if (groups.TryGetValue("department", out var departmentIds))
        {
            var rows = await uow.Department.GetAll().Where(d => departmentIds.Contains(d.Id)).Select(d => new { d.Id, d.Name }).ToListAsync(ct);
            foreach (var row in rows)
            {
                names[("department", row.Id)] = row.Name;
            }
        }

        if (groups.TryGetValue("credential", out var linkIds))
        {
            var rows = await uow.CredentialLink.GetAll().Where(l => linkIds.Contains(l.Id)).Select(l => new { l.Id, l.Title }).ToListAsync(ct);
            foreach (var row in rows)
            {
                names[("credential", row.Id)] = row.Title;
            }
        }
        if (groups.TryGetValue("template", out var templateIds))
        {
            var rows = await uow.CredentialTemplate.GetAll().Where(t => templateIds.Contains(t.Id)).Select(t => new { t.Id, t.Name }).ToListAsync(ct);
            foreach (var row in rows)
            {
                names[("template", row.Id)] = row.Name;
            }
        }

        var result = new Dictionary<(string Type, string Id), string>();
        foreach (var (type, rawId) in list)
        {
            var kind = Kind(type);
            if (kind is null || rawId is null || !Guid.TryParse(rawId, out var id))
            {
                continue;
            }
            if (names.TryGetValue((kind, id), out var name))
            {
                result[(type, rawId)] = name;
            }
        }
        return result;
    }

    public static string? Find(Dictionary<(string Type, string Id), string> names, string type, string? id)
    {
        if (id is null)
        {
            return null;
        }
        if (names.TryGetValue((type, id), out var name))
        {
            return name;
        }
        return null;
    }

    private static string? Kind(string entityType)
    {
        switch (entityType)
        {
            case "AppUser":
            case "User":
                return "user";
            case "AppRole":
            case "Role":
                return "role";
            case "Department":
                return "department";
            case "CredentialLink":
                return "credential";
            case "CredentialTemplate":
                return "template";
            default:
                return null;
        }
    }
}
