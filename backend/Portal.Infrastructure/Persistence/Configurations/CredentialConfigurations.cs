using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Portal.Domain.Entities;

namespace Portal.Infrastructure.Persistence.Configurations;

internal static class JsonColumn
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static PropertyBuilder<T> AsJson<T>(this PropertyBuilder<T> property) where T : class, new()
    {
        property.HasColumnType("jsonb").HasConversion(
            value => JsonSerializer.Serialize(value, Options),
            json => JsonSerializer.Deserialize<T>(json, Options) ?? new T(),
            new ValueComparer<T>(
                (left, right) => JsonSerializer.Serialize(left, Options) == JsonSerializer.Serialize(right, Options),
                value => JsonSerializer.Serialize(value, Options).GetHashCode(),
                value => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Options), Options) ?? new T()));
        return property;
    }
}

public class CredentialLinkConfiguration : IEntityTypeConfiguration<CredentialLink>
{
    public void Configure(EntityTypeBuilder<CredentialLink> b)
    {
        b.ToTable("credential_links");
        b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.AuthMode).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Message).HasMaxLength(2000);
        b.Property(x => x.RecipientName).HasMaxLength(200).IsRequired();
        b.Property(x => x.RecipientEmail).HasMaxLength(254).IsRequired();
        b.Property(x => x.TokenNonce).HasMaxLength(64).IsRequired();
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.PasscodeHash).HasMaxLength(64);
        b.Property(x => x.RevokeReason).HasMaxLength(500);
        b.Property(x => x.ReferenceCode).HasMaxLength(20);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Fields).WithOne().HasForeignKey(x => x.LinkId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => new { x.Kind, x.CreatedAt });
        b.HasIndex(x => x.CreatedById);
    }
}

public class CredentialFieldConfiguration : IEntityTypeConfiguration<CredentialField>
{
    public void Configure(EntityTypeBuilder<CredentialField> b)
    {
        b.ToTable("credential_fields");
        b.Property(x => x.Spec).AsJson();
        b.HasOne(x => x.Value).WithOne().HasForeignKey<CredentialValue>(x => x.FieldId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.LinkId);
    }
}

public class CredentialValueConfiguration : IEntityTypeConfiguration<CredentialValue>
{
    public void Configure(EntityTypeBuilder<CredentialValue> b)
    {
        b.ToTable("credential_values");
        b.HasKey(x => x.FieldId);
        b.Property(x => x.SecretName).HasMaxLength(127);
        b.Property(x => x.PassphraseSecretName).HasMaxLength(127);
        b.Property(x => x.NumberValue).HasPrecision(28, 6);
        b.Property(x => x.FileKey).HasMaxLength(100);
        b.Property(x => x.FileName).HasMaxLength(260);
        b.Property(x => x.Fingerprint).HasMaxLength(80);
        b.Property(x => x.KeyInfo).HasMaxLength(40);
    }
}

public class CredentialViewConfiguration : IEntityTypeConfiguration<CredentialView>
{
    public void Configure(EntityTypeBuilder<CredentialView> b)
    {
        b.ToTable("credential_views");
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.Device).HasMaxLength(200);
        b.HasOne<CredentialLink>().WithMany().HasForeignKey(x => x.LinkId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.LinkId);
    }
}

public class CredentialOtpConfiguration : IEntityTypeConfiguration<CredentialOtp>
{
    public void Configure(EntityTypeBuilder<CredentialOtp> b)
    {
        b.ToTable("credential_otps");
        b.Property(x => x.CodeHash).HasMaxLength(64).IsRequired();
        b.HasOne<CredentialLink>().WithMany().HasForeignKey(x => x.LinkId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.LinkId);
    }
}

public class CredentialSessionConfiguration : IEntityTypeConfiguration<CredentialSession>
{
    public void Configure(EntityTypeBuilder<CredentialSession> b)
    {
        b.ToTable("credential_sessions");
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.HasOne<CredentialLink>().WithMany().HasForeignKey(x => x.LinkId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.LinkId);
    }
}

public class CredentialEventConfiguration : IEntityTypeConfiguration<CredentialEvent>
{
    public void Configure(EntityTypeBuilder<CredentialEvent> b)
    {
        b.ToTable("credential_events");
        b.Property(x => x.Type).HasMaxLength(40).IsRequired();
        b.Property(x => x.ActorName).HasMaxLength(200);
        b.Property(x => x.Args).HasColumnType("jsonb");
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.Device).HasMaxLength(200);
        b.HasOne<CredentialLink>().WithMany().HasForeignKey(x => x.LinkId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.LinkId, x.At });
    }
}

public class CredentialTemplateConfiguration : IEntityTypeConfiguration<CredentialTemplate>
{
    public void Configure(EntityTypeBuilder<CredentialTemplate> b)
    {
        b.ToTable("credential_templates");
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.UsedFor).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Fields).AsJson();
        b.Property(x => x.UpdatedByName).HasMaxLength(200);
    }
}

public class CredentialTemplateUseConfiguration : IEntityTypeConfiguration<CredentialTemplateUse>
{
    public void Configure(EntityTypeBuilder<CredentialTemplateUse> b)
    {
        b.ToTable("credential_template_uses");
        b.HasOne<CredentialTemplate>().WithMany().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.TemplateId);
        b.HasIndex(x => new { x.UserId, x.At });
    }
}

public class CredentialSecretConfiguration : IEntityTypeConfiguration<CredentialSecret>
{
    public void Configure(EntityTypeBuilder<CredentialSecret> b)
    {
        b.ToTable("credential_secrets");
        b.HasKey(x => x.Name);
        b.Property(x => x.Name).HasMaxLength(127);
        b.Property(x => x.Cipher).IsRequired();
    }
}
