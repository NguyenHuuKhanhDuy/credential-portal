using Portal.Domain.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Portal.Domain.Entities;

namespace Portal.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser, AppRole, Guid>(options)
{
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Menu> Menus => Set<Menu>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<EmailChange> EmailChanges => Set<EmailChange>();
    public DbSet<ExportFile> ExportFiles => Set<ExportFile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<PermissionGroup> PermissionGroups => Set<PermissionGroup>();
    public DbSet<SearchAction> SearchActions => Set<SearchAction>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<EmailTemplateDefault> EmailTemplateDefaults => Set<EmailTemplateDefault>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<CredentialLink> CredentialLinks => Set<CredentialLink>();
    public DbSet<CredentialField> CredentialFields => Set<CredentialField>();
    public DbSet<CredentialValue> CredentialValues => Set<CredentialValue>();
    public DbSet<CredentialView> CredentialViews => Set<CredentialView>();
    public DbSet<CredentialOtp> CredentialOtps => Set<CredentialOtp>();
    public DbSet<CredentialSession> CredentialSessions => Set<CredentialSession>();
    public DbSet<CredentialEvent> CredentialEvents => Set<CredentialEvent>();
    public DbSet<CredentialTemplate> CredentialTemplates => Set<CredentialTemplate>();
    public DbSet<CredentialTemplateUse> CredentialTemplateUses => Set<CredentialTemplateUse>();
    public DbSet<CredentialSecret> CredentialSecrets => Set<CredentialSecret>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema(DatabaseSchema.Name);
        b.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Two saves made from the same copy: the second one fails instead of overwriting the first.
        foreach (var type in b.Model.GetEntityTypes().Where(t => typeof(IVersioned).IsAssignableFrom(t.ClrType)).ToList())
        {
            b.Entity(type.ClrType).Property(nameof(IVersioned.Version)).IsConcurrencyToken().HasDefaultValue(1).ValueGeneratedNever();
        }
    }
}
