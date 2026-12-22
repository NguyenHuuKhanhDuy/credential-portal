using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Storage;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Infrastructure.Persistence;

namespace Portal.Infrastructure.Repositories;

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public IRepository<AppUser> User { get; } = new Repository<AppUser>(db);
    public IRepository<AppRole> Role { get; } = new Repository<AppRole>(db);
    public IRepository<RolePermission> RolePermission { get; } = new Repository<RolePermission>(db);
    public IRepository<Department> Department { get; } = new Repository<Department>(db);
    public IRepository<Permission> Permission { get; } = new Repository<Permission>(db);
    public IRepository<Menu> Menu { get; } = new Repository<Menu>(db);
    public IRepository<PermissionGroup> PermissionGroup { get; } = new Repository<PermissionGroup>(db);
    public IRepository<SearchAction> SearchAction { get; } = new Repository<SearchAction>(db);
    public IRepository<NotificationTemplate> NotificationTemplate { get; } = new Repository<NotificationTemplate>(db);
    public IRepository<EmailTemplate> EmailTemplate { get; } = new Repository<EmailTemplate>(db);
    public IRepository<EmailTemplateDefault> EmailTemplateDefault { get; } = new Repository<EmailTemplateDefault>(db);
    public IRepository<CredentialLink> CredentialLink { get; } = new Repository<CredentialLink>(db);
    public IRepository<CredentialField> CredentialField { get; } = new Repository<CredentialField>(db);
    public IRepository<CredentialValue> CredentialValue { get; } = new Repository<CredentialValue>(db);
    public IRepository<CredentialView> CredentialView { get; } = new Repository<CredentialView>(db);
    public IRepository<CredentialOtp> CredentialOtp { get; } = new Repository<CredentialOtp>(db);
    public IRepository<CredentialSession> CredentialSession { get; } = new Repository<CredentialSession>(db);
    public IRepository<CredentialEvent> CredentialEvent { get; } = new Repository<CredentialEvent>(db);
    public IRepository<CredentialTemplate> CredentialTemplate { get; } = new Repository<CredentialTemplate>(db);
    public IRepository<CredentialTemplateUse> CredentialTemplateUse { get; } = new Repository<CredentialTemplateUse>(db);
    public IRepository<RefreshToken> RefreshToken { get; } = new Repository<RefreshToken>(db);
    public IRepository<Invitation> Invitation { get; } = new Repository<Invitation>(db);
    public IRepository<EmailChange> EmailChange { get; } = new Repository<EmailChange>(db);
    public IRepository<ExportFile> ExportFile { get; } = new Repository<ExportFile>(db);
    public IRepository<AuditLog> AuditLog { get; } = new Repository<AuditLog>(db);
    public IRepository<Notification> Notification { get; } = new Repository<Notification>(db);
    public IRepository<NotificationPreference> NotificationPreference { get; } = new Repository<NotificationPreference>(db);

    public IQueryable<IdentityUserRole<Guid>> UserRoles => db.UserRoles;
    public void AddUserRole(Guid userId, Guid roleId)
    {
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = userId, RoleId = roleId });
    }
    public void RemoveUserRoles(IEnumerable<IdentityUserRole<Guid>> rows)
    {
        db.UserRoles.RemoveRange(rows);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
    }
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
    {
        return db.Database.BeginTransactionAsync(ct);
    }

    public void Dispose()
    {
        db.Dispose();
    }
    public ValueTask DisposeAsync()
    {
        return db.DisposeAsync();
    }
}
