using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Constants;
using Portal.Application.Options;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Seeding;

/// <summary>Idempotent: creates system roles, syncs administrator permissions and creates the first administrator when none exists. The catalog must already be loaded (see CatalogLoader).</summary>
public class DatabaseSeeder(AppDbContext db, UserManager<AppUser> users, PermissionCatalog catalog, IOptions<SeedOptions> seed, IOptions<AuthOptions> auth, ILogger<DatabaseSeeder> logger, TimeProvider time)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        var admin = await EnsureRoleAsync(ApplicationConstant.Roles.Administrator, "Toàn quyền hệ thống", RoleAudience.Both, "QT", 1, requiresTwoFactor: true, ct);
        var employee = await EnsureRoleAsync(ApplicationConstant.Roles.Employee, "Truy cập site nhân viên", RoleAudience.Staff, "NV", 5, requiresTwoFactor: false, ct);

        // The administrator role always holds every declared permission (synced at each startup).
        var have = await db.RolePermissions.Where(rp => rp.RoleId == admin.Id).Select(rp => rp.PermissionCode).ToListAsync(ct);
        foreach (var def in catalog.Groups.SelectMany(g => g.Permissions).Where(d => !have.Contains(d.Code)))
            db.RolePermissions.Add(new RolePermission { Id = Guid.NewGuid(), RoleId = admin.Id, PermissionCode = def.Code, Scope = def.SupportsScope ? PermissionScope.Company : null });
        await db.SaveChangesAsync(ct);

        if (!seed.Value.Enabled)
        {
            return;
        }
        var adminUserIds = await db.UserRoles.Where(ur => ur.RoleId == admin.Id).Select(ur => ur.UserId).ToListAsync(ct);
        if (adminUserIds.Count > 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(seed.Value.AdminPassword))
            throw new InvalidOperationException("Seed:AdminPassword is required (set via environment variable Seed__AdminPassword) to create the first administrator.");

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = seed.Value.AdminEmail,
            Email = seed.Value.AdminEmail,
            EmailConfirmed = true,
            FullName = seed.Value.AdminFullName,
            Status = UserStatus.Active,
            LockoutEnabled = true,
            TwoFactorRequiredBy = time.GetUtcNow().UtcDateTime.AddDays(auth.Value.TwoFactorGraceDays),
        };
        var created = await users.CreateAsync(user, seed.Value.AdminPassword);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException("Cannot create first administrator: " + string.Join("; ", created.Errors.Select(e => e.Code)));
        }
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = admin.Id });
        await db.SaveChangesAsync(ct);
        logger.LogWarning("First administrator {Email} created. Change the password and enable 2FA after the first sign-in.", user.Email);
        if (!await db.Roles.AnyAsync(r => r.IsDefault, ct))
        {
            employee.IsDefault = true;
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task<AppRole> EnsureRoleAsync(string name, string description, string audience, string mark, int tint, bool requiresTwoFactor, CancellationToken ct)
    {
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == name, ct);
        if (role is not null)
        {
            return role;
        }
        role = new AppRole { Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToUpperInvariant(), Description = description, Audience = audience, Mark = mark, Tint = tint, IsSystem = true, RequiresTwoFactor = requiresTwoFactor };
        db.Roles.Add(role);
        await db.SaveChangesAsync(ct);
        return role;
    }
}
