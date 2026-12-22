using Portal.Application.Permissions;

namespace Portal.Application.Features.Notifications;

public record NotificationTypeDefinition(string Type, string? Permission, bool Mandatory, bool DefaultInApp, bool DefaultEmail, bool Configurable = true, bool ActionRequired = false);

public static class NotificationTypes
{
    public const string RolePermissionsChanged = "role_permissions_changed";
    public const string UserLocked = "user_locked";
    public const string InviteAccepted = "invite_accepted";
    public const string SettingsChanged = "settings_changed";
    public const string Maintenance = "maintenance";
    public const string NewDeviceLogin = "new_device_login";
    public const string ExportReady = "export_ready";
    public const string CredentialOpened = "credential_opened";
    public const string CredentialSubmitted = "credential_submitted";
    public const string CredentialViewed = "credential_viewed";
    public const string CredentialUsedUp = "credential_used_up";
    public const string CredentialLocked = "credential_locked";

    public static readonly IReadOnlyList<NotificationTypeDefinition> All =
    [
        new(RolePermissionsChanged, Perms.RolesView, false, true, true),
        new(UserLocked, Perms.UsersView, false, true, true),
        new(InviteAccepted, Perms.UsersView, false, true, false),
        new(SettingsChanged, Perms.SettingsView, false, true, true),
        new(Maintenance, null, true, true, true),
        new(NewDeviceLogin, null, true, true, true),
        new(ExportReady, null, false, true, false, Configurable: false),
        new(CredentialOpened, Perms.CredentialRequestsView, false, true, true),
        new(CredentialSubmitted, Perms.CredentialRequestsView, false, true, true),
        new(CredentialViewed, Perms.CredentialSharesView, false, true, true),
        new(CredentialUsedUp, Perms.CredentialSharesView, false, true, true),
        new(CredentialLocked, Perms.CredentialRequestsView, false, true, true),
    ];

    public static NotificationTypeDefinition? Find(string type)
    {
        return All.FirstOrDefault(t => t.Type == type);
    }
}
