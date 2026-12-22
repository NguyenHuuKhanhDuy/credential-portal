using Microsoft.EntityFrameworkCore.Storage;
using Portal.Domain.Entities;

namespace Portal.Application.Common.Interfaces;

public interface IRepository<T> where T : class
{
    IQueryable<T> GetAll();
    Task<T?> FindAsync(object id, CancellationToken ct = default);
    void Add(T entity);
    void AddRange(IEnumerable<T> entities);
    void Remove(T entity);
    void RemoveRange(IEnumerable<T> entities);
}

public interface IUnitOfWork : IAsyncDisposable, IDisposable
{
    IRepository<AppUser> User { get; }
    IRepository<AppRole> Role { get; }
    IRepository<RolePermission> RolePermission { get; }
    IRepository<Department> Department { get; }
    IRepository<Permission> Permission { get; }
    IRepository<Menu> Menu { get; }
    IRepository<PermissionGroup> PermissionGroup { get; }
    IRepository<SearchAction> SearchAction { get; }
    IRepository<NotificationTemplate> NotificationTemplate { get; }
    IRepository<EmailTemplate> EmailTemplate { get; }
    IRepository<EmailTemplateDefault> EmailTemplateDefault { get; }
    IRepository<RefreshToken> RefreshToken { get; }
    IRepository<Invitation> Invitation { get; }
    IRepository<EmailChange> EmailChange { get; }
    IRepository<ExportFile> ExportFile { get; }
    IRepository<AuditLog> AuditLog { get; }
    IRepository<Notification> Notification { get; }
    IRepository<NotificationPreference> NotificationPreference { get; }
    IRepository<CredentialLink> CredentialLink { get; }
    IRepository<CredentialField> CredentialField { get; }
    IRepository<CredentialValue> CredentialValue { get; }
    IRepository<CredentialView> CredentialView { get; }
    IRepository<CredentialOtp> CredentialOtp { get; }
    IRepository<CredentialSession> CredentialSession { get; }
    IRepository<CredentialEvent> CredentialEvent { get; }
    IRepository<CredentialTemplate> CredentialTemplate { get; }
    IRepository<CredentialTemplateUse> CredentialTemplateUse { get; }

    IQueryable<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>> UserRoles { get; }
    void AddUserRole(Guid userId, Guid roleId);
    void RemoveUserRoles(IEnumerable<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>> rows);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
}
