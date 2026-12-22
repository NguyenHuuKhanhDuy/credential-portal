using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Attributes;
using Portal.Domain.Common;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Infrastructure.Persistence.Interceptors;

/// <summary>Fills CreatedAt/UpdatedAt/By and writes AuditLog rows for IAuditableEntity inside the same transaction as the data. [AuditIgnore] properties are never written.</summary>
public class AuditSaveChangesInterceptor(ICurrentUser currentUser, TimeProvider time) : SaveChangesInterceptor
{
    private static readonly Dictionary<Type, HashSet<string>> IgnoredCache = new();

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    private void Apply(DbContext? ctx)
    {
        if (ctx is null)
        {
            return;
        }
        var now = time.GetUtcNow().UtcDateTime;
        var actor = currentUser.UserId?.ToString() ?? "system";
        var logs = new List<AuditLog>();

        // Snapshot first: audit rows are added to the context while iterating.
        var entries = ctx.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        foreach (var entry in entries)
        {
            if (entry.Entity is not IAuditableEntity auditable)
            {
                continue;
            }

            if (entry.State == EntityState.Added)
            {
                auditable.CreatedAt = now;
                auditable.CreatedBy = actor;
            }
            else if (entry.State == EntityState.Modified)
            {
                auditable.UpdatedAt = now;
                auditable.UpdatedBy = actor;
            }

            var changes = BuildChanges(entry);
            if (entry.State == EntityState.Modified && changes.Count == 0)
            {
                continue;
            }

            logs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                At = now,
                ActorId = currentUser.UserId,
                ActorName = currentUser.DisplayName,
                Action = entry.State switch { EntityState.Added => AuditAction.Create, EntityState.Deleted => AuditAction.Delete, _ => AuditAction.Update },
                EntityType = entry.Entity.GetType().Name,
                EntityId = KeyOf(entry),
                Changes = changes.Count == 0 ? null : JsonSerializer.Serialize(changes),
                TraceId = currentUser.TraceId,
                IpAddress = currentUser.IpAddress,
                DeviceLabel = Services.DeviceParser.Parse(currentUser.UserAgent).Label,
                SessionId = currentUser.SessionId
            });
        }

        if (logs.Count > 0)
        {
            ctx.Set<AuditLog>().AddRange(logs);
        }
    }

    private static string? KeyOf(EntityEntry entry)
    {
        return entry.Metadata.FindPrimaryKey()?.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString()).FirstOrDefault();
    }

    private static List<object> BuildChanges(EntityEntry entry)
    {
        var ignored = IgnoredFor(entry.Entity.GetType());
        var list = new List<object>();
        foreach (var p in entry.Properties)
        {
            var name = p.Metadata.Name;
            if (ignored.Contains(name) || p.Metadata.IsPrimaryKey())
            {
                continue;
            }
            switch (entry.State)
            {
                case EntityState.Added:
                    if (p.CurrentValue is not null)
                    {
                        list.Add(new { field = name, old = (string?)null, @new = Str(p.CurrentValue) });
                    }
                    break;
                case EntityState.Deleted:
                    if (p.OriginalValue is not null)
                    {
                        list.Add(new { field = name, old = Str(p.OriginalValue), @new = (string?)null });
                    }
                    break;
                case EntityState.Modified when p.IsModified && !Equals(p.OriginalValue, p.CurrentValue):
                    list.Add(new { field = name, old = Str(p.OriginalValue), @new = Str(p.CurrentValue) });
                    break;
            }
        }
        return list;
    }

    private static string? Str(object? v)
    {
        return v switch { null => null, DateTime d => d.ToString("O"), _ => v.ToString() };
    }

    private static HashSet<string> IgnoredFor(Type type)
    {
        lock (IgnoredCache)
        {
            if (IgnoredCache.TryGetValue(type, out var set))
            {
                return set;
            }
            set = type.GetProperties().Where(p => p.GetCustomAttribute<AuditIgnoreAttribute>(true) != null).Select(p => p.Name).ToHashSet();
            // Identity security fields are never audited.
            foreach (var n in new[] { "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "AccessFailedCount", "LockoutEnd", "NormalizedEmail", "NormalizedUserName", "NormalizedName" })
            {
                set.Add(n);
            }
            IgnoredCache[type] = set;
            return set;
        }
    }
}
