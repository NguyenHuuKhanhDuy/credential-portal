using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Portal.Domain.Entities;
using Portal.Infrastructure.Persistence.Converters;

namespace Portal.Infrastructure.Persistence.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> b)
    {
        b.ToTable("users");
        b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        b.Property(x => x.JobTitle).HasMaxLength(200);
        b.Property(x => x.AvatarUrl).HasMaxLength(500);
        b.Property(x => x.PreferredLanguage).HasMaxLength(10);
        b.Property(x => x.Theme).HasMaxLength(10);
        b.Property(x => x.Density).HasMaxLength(12);
        b.Property(x => x.TimeZone).HasMaxLength(64);
        b.Property(x => x.DateFormat).HasMaxLength(16);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        b.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.DepartmentId);
        b.Ignore(x => x.Roles);
    }
}

public class AppRoleConfiguration : IEntityTypeConfiguration<AppRole>
{
    public void Configure(EntityTypeBuilder<AppRole> b)
    {
        b.ToTable("roles");
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.Audience).HasMaxLength(100);
        b.HasIndex(x => x.IsDefault).IsUnique().HasFilter("\"IsDefault\"");
        b.Property(x => x.Mark).HasMaxLength(4);
        b.HasMany(x => x.Permissions).WithOne(x => x.Role).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.ToTable("role_permissions");
        b.HasKey(x => x.Id);
        b.Property(x => x.PermissionCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.Scope).HasConversion<string>().HasMaxLength(16);
        b.HasIndex(x => new { x.RoleId, x.PermissionCode }).IsUnique();
        b.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionCode).HasPrincipalKey(x => x.Code).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b)
    {
        b.ToTable("permissions");
        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasMaxLength(100);
        b.Property(x => x.GroupKey).HasMaxLength(50).IsRequired();
        b.Property(x => x.MenuKey).HasMaxLength(100).IsRequired();
        b.Property(x => x.Title).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.Description).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.MaxScope).HasConversion<string>().HasMaxLength(16);
        b.HasIndex(x => x.GroupKey);
    }
}

public class MenuConfiguration : IEntityTypeConfiguration<Menu>
{
    public void Configure(EntityTypeBuilder<Menu> b)
    {
        b.ToTable("menus");
        b.HasKey(x => x.Id);
        b.Property(x => x.Key).HasMaxLength(100).IsRequired();
        b.Property(x => x.SectionKey).HasMaxLength(50);
        b.Property(x => x.Title).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.Icon).HasMaxLength(50);
        b.Property(x => x.Path).HasMaxLength(200);
        b.Property(x => x.PermissionCode).HasMaxLength(100);
        b.HasIndex(x => x.Key).IsUnique();
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Permission).WithMany().HasForeignKey(x => x.PermissionCode).HasPrincipalKey(x => x.Code).OnDelete(DeleteBehavior.SetNull);
    }
}

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("departments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
        b.Property(x => x.Code).HasMaxLength(30).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.Path).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.Path);
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.HeadUserId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("refresh_tokens");
        b.HasKey(x => x.Id);
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.UserAgent).HasMaxLength(500);
        b.Property(x => x.DeviceLabel).HasMaxLength(200);
        b.Property(x => x.DeviceKind).HasMaxLength(20);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.Location).HasMaxLength(200);
        b.Property(x => x.RevokedReason).HasMaxLength(100);
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.FamilyId);
        b.HasIndex(x => new { x.UserId, x.RevokedAt });
    }
}

public class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> b)
    {
        b.ToTable("invitations");
        b.HasKey(x => x.Id);
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}

public class EmailChangeConfiguration : IEntityTypeConfiguration<EmailChange>
{
    public void Configure(EntityTypeBuilder<EmailChange> b)
    {
        b.ToTable("email_changes");
        b.HasKey(x => x.Id);
        b.Property(x => x.NewEmail).HasMaxLength(256).IsRequired();
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.HasKey(x => x.Id);
        b.Property(x => x.ActorName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Action).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(100);
        b.Property(x => x.Changes).HasColumnType("jsonb");
        b.Property(x => x.Summary).HasMaxLength(500);
        b.Property(x => x.DeviceLabel).HasMaxLength(200);
        b.Property(x => x.TraceId).HasMaxLength(64);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.HasIndex(x => x.At);
        b.HasIndex(x => x.ActorId);
        b.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("system_settings");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(64);
        b.Property(x => x.Value).HasColumnType("jsonb").IsRequired();
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("notifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Type).HasMaxLength(64).IsRequired();
        b.Property(x => x.ArgsJson).HasColumnType("jsonb").IsRequired();
        b.Property(x => x.Path).HasMaxLength(300);
        b.HasIndex(x => new { x.UserId, x.CreatedAt });
    }
}

public class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> b)
    {
        b.ToTable("notification_preferences");
        b.HasKey(x => new { x.UserId, x.Type });
        b.Property(x => x.Type).HasMaxLength(64);
    }
}

public class PermissionGroupConfiguration : IEntityTypeConfiguration<PermissionGroup>
{
    public void Configure(EntityTypeBuilder<PermissionGroup> b)
    {
        b.ToTable("permission_groups");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(50);
        b.Property(x => x.Name).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.Description).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.TagLabel).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb");
        b.Property(x => x.Tag).HasMaxLength(30);
    }
}

public class SearchActionConfiguration : IEntityTypeConfiguration<SearchAction>
{
    public void Configure(EntityTypeBuilder<SearchAction> b)
    {
        b.ToTable("search_actions");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(64);
        b.Property(x => x.Title).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.Path).HasMaxLength(200).IsRequired();
        b.Property(x => x.PermissionCode).HasMaxLength(100);
    }
}

public class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> b)
    {
        b.ToTable("notification_templates");
        b.HasKey(x => x.Type);
        b.Property(x => x.Type).HasMaxLength(64);
        b.Property(x => x.Subject).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.Body).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
    }
}

public class EmailTemplateConfiguration : IEntityTypeConfiguration<EmailTemplate>
{
    public void Configure(EntityTypeBuilder<EmailTemplate> b)
    {
        b.ToTable("email_templates");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(64);
        b.Property(x => x.Fields).HasConversion<LocalizedFieldsConverter, LocalizedFieldsComparer>().HasColumnType("jsonb").IsRequired();
        b.Property(x => x.UpdatedByName).HasMaxLength(200);
    }
}

public class EmailTemplateDefaultConfiguration : IEntityTypeConfiguration<EmailTemplateDefault>
{
    public void Configure(EntityTypeBuilder<EmailTemplateDefault> b)
    {
        b.ToTable("email_template_defaults");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(64);
        b.Property(x => x.Fields).HasConversion<LocalizedFieldsConverter, LocalizedFieldsComparer>().HasColumnType("jsonb").IsRequired();
    }
}

public class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> b)
    {
        b.ToTable("labels");
        b.HasKey(x => new { x.Group, x.Key });
        b.Property(x => x.Group).HasMaxLength(50);
        b.Property(x => x.Key).HasMaxLength(150);
        b.Property(x => x.Name).HasConversion<LocalizedTextConverter, LocalizedTextComparer>().HasColumnType("jsonb").IsRequired();
    }
}

public class ExportFileConfiguration : IEntityTypeConfiguration<ExportFile>
{
    public void Configure(EntityTypeBuilder<ExportFile> b)
    {
        b.ToTable("export_files");
        b.HasKey(x => x.Id);
        b.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        b.HasIndex(x => x.OwnerId);
        b.HasIndex(x => x.ExpiresAt);
    }
}
