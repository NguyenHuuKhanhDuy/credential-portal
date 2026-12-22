using Portal.Domain.Entities;

namespace Portal.Application.Permissions;

/// <summary>
/// Permission catalog held in memory. The data lives in the database (added through migrations) and is loaded
/// once at startup, so permission checks never hit the database for the catalog itself.
/// </summary>
public class PermissionCatalog
{
    private sealed class Snapshot
    {
        public IReadOnlyList<PermissionGroupDefinition> Groups { get; init; } = [];
        public Dictionary<string, PermissionDefinition> ByCode { get; init; } = new(StringComparer.Ordinal);
    }

    private volatile Snapshot _snapshot = new();

    public IReadOnlyList<PermissionGroupDefinition> Groups
    {
        get
        {
            return _snapshot.Groups;
        }
    }

    public IReadOnlyCollection<string> AllCodes
    {
        get
        {
            return _snapshot.ByCode.Keys;
        }
    }

    public void Load(IEnumerable<PermissionGroup> groups, IEnumerable<Permission> permissions)
    {
        var rows = permissions.OrderBy(p => p.SortOrder).ToList();
        var byCode = new Dictionary<string, PermissionDefinition>(StringComparer.Ordinal);
        var definitions = new List<PermissionGroupDefinition>();
        foreach (var group in groups.OrderBy(g => g.SortOrder))
        {
            var items = new List<PermissionDefinition>();
            foreach (var row in rows.Where(p => p.GroupKey == group.Key))
            {
                var definition = new PermissionDefinition(row.Code, row.MenuKey, row.Sensitive, row.SupportsScope, row.MaxScope, row.Irreversible);
                items.Add(definition);
                byCode[row.Code] = definition;
            }
            definitions.Add(new PermissionGroupDefinition(group.Key, group.Tag, items));
        }

        _snapshot = new Snapshot { Groups = definitions, ByCode = byCode };
    }

    public bool Contains(string code)
    {
        return _snapshot.ByCode.ContainsKey(code);
    }

    public PermissionDefinition? Find(string code)
    {
        return _snapshot.ByCode.GetValueOrDefault(code);
    }
}
