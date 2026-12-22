using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Common;
using Portal.Domain.Entities;

namespace Portal.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Raises the version of a record when something a person can edit changes (including its permission or role rows),
/// and announces the change after it is saved. Sign-in bookkeeping such as last activity never raises it.
/// </summary>
public class VersionSaveChangesInterceptor(ICurrentUser current, TimeProvider time, IRealtimePublisher realtime) : SaveChangesInterceptor
{
    private static readonly Dictionary<Type, string[]> Watched = new()
    {
        [typeof(AppUser)] = ["FullName", "Email", "PhoneNumber", "JobTitle", "DepartmentId", "Status", "TwoFactorEnabled", "LockReason"],
        [typeof(AppRole)] = ["Name", "Description", "Audience", "IsDefault", "RequiresTwoFactor"],
        [typeof(Department)] = ["Name", "Code", "Description", "ParentId", "HeadUserId"],
        [typeof(SystemSetting)] = ["Value"],
        [typeof(EmailTemplate)] = ["Fields"],
    };

    private readonly List<RealtimeEntityChange> _pending = [];

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (eventData.Context is { } context)
        {
            await ApplyAsync(context, ct);
        }
        return await base.SavingChangesAsync(eventData, result, ct);
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        var changes = _pending.ToList();
        _pending.Clear();
        foreach (var change in changes)
        {
            await realtime.EntityChangedAsync(change);
        }
        return await base.SavedChangesAsync(eventData, result, ct);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken ct = default)
    {
        _pending.Clear();
        return base.SaveChangesFailedAsync(eventData, ct);
    }

    private async Task ApplyAsync(DbContext context, CancellationToken ct)
    {
        var entries = context.ChangeTracker.Entries().ToList();
        var changed = new HashSet<IVersioned>(ReferenceEqualityComparer.Instance);

        foreach (var entry in entries)
        {
            if (entry.Entity is not IVersioned record || !Watched.TryGetValue(entry.Entity.GetType(), out var names))
            {
                continue;
            }
            // A settings group has no row until its first save, so that save is a change too.
            var firstSave = entry.State == EntityState.Added && entry.Entity is SystemSetting;
            if (firstSave || entry.State == EntityState.Deleted || (entry.State == EntityState.Modified && names.Any(n => Differs(entry.Property(n)))))
            {
                changed.Add(record);
            }
        }

        var parents = RoleIdsWithChangedPermissions(entries).Select(id => (Type: typeof(AppRole), Id: id))
            .Concat(entries.Where(e => e.Entity is IdentityUserRole<Guid> && e.State is EntityState.Added or EntityState.Deleted)
                .Select(e => (Type: typeof(AppUser), Id: ((IdentityUserRole<Guid>)e.Entity).UserId)))
            .Distinct()
            .ToList();
        // Rows written by the system itself (seeding) are not an edit anyone has to hear about.
        if (current.UserId is null)
        {
            parents.Clear();
        }
        foreach (var (type, id) in parents)
        {
            var parent = await context.FindAsync(type, [id], ct);
            if (parent is IVersioned record && context.Entry(parent).State is not (EntityState.Added or EntityState.Deleted))
            {
                changed.Add(record);
            }
        }

        var now = time.GetUtcNow().UtcDateTime;
        var by = current.UserId is null ? null : current.DisplayName;
        foreach (var record in changed)
        {
            var entry = context.Entry((object)record);
            if (entry.State != EntityState.Deleted)
            {
                // Written through the entry: change detection has already run for this save.
                var next = entry.State == EntityState.Added ? record.Version : record.Version + 1;
                entry.Property(nameof(IVersioned.Version)).CurrentValue = next;
                entry.Property(nameof(IVersioned.VersionedBy)).CurrentValue = by;
                entry.Property(nameof(IVersioned.VersionedAt)).CurrentValue = now;
            }
            var (type, id) = Describe(record);
            _pending.Add(new RealtimeEntityChange(type, id, record.Version, by, now));
        }
    }

    private static bool Differs(PropertyEntry property)
    {
        return property.IsModified && !property.Metadata.GetValueComparer().Equals(property.OriginalValue, property.CurrentValue);
    }

    /// <summary>Saving a role rewrites its permission rows, so only a different set of grants counts.</summary>
    private static IEnumerable<Guid> RoleIdsWithChangedPermissions(List<EntityEntry> entries)
    {
        return entries
            .Where(e => e.Entity is RolePermission && e.State is EntityState.Added or EntityState.Deleted)
            .GroupBy(e => ((RolePermission)e.Entity).RoleId)
            .Where(g => !Grants(g, EntityState.Added).SetEquals(Grants(g, EntityState.Deleted)))
            .Select(g => g.Key);
    }

    private static HashSet<string> Grants(IEnumerable<EntityEntry> entries, EntityState state)
    {
        return entries.Where(e => e.State == state).Select(e => (RolePermission)e.Entity).Select(p => $"{p.PermissionCode}:{p.Scope}").ToHashSet();
    }

    private static (string Type, string Id) Describe(IVersioned record)
    {
        return record switch
        {
            AppUser user => (RealtimeEntities.User, user.Id.ToString()),
            AppRole role => (RealtimeEntities.Role, role.Id.ToString()),
            Department department => (RealtimeEntities.Department, department.Id.ToString()),
            SystemSetting setting => (RealtimeEntities.Settings, setting.Key),
            EmailTemplate template => (RealtimeEntities.EmailTemplate, template.Key),
            _ => throw new InvalidOperationException($"No realtime name for {record.GetType().Name}"),
        };
    }
}
