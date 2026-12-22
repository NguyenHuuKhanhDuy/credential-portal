using Microsoft.EntityFrameworkCore;
using Portal.Application.Localization;
using Portal.Application.Permissions;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Seeding;

/// <summary>Loads the catalog tables (permissions and labels) into memory once at startup. Writes nothing to the database.</summary>
public class CatalogLoader(AppDbContext db, PermissionCatalog permissions, LabelCatalog labels)
{
    public async Task LoadAsync(CancellationToken ct = default)
    {
        var labelRows = await db.Labels.AsNoTracking().ToListAsync(ct);
        labels.Load(labelRows);

        var groups = await db.PermissionGroups.AsNoTracking().ToListAsync(ct);
        var permissionRows = await db.Permissions.AsNoTracking().ToListAsync(ct);
        permissions.Load(groups, permissionRows);
    }
}
