namespace Portal.Application.Common.Interfaces;

/// <summary>Kinds of records a screen can watch for changes.</summary>
public static class RealtimeEntities
{
    public const string User = "user";
    public const string Role = "role";
    public const string Department = "department";
    public const string Settings = "settings";
    public const string EmailTemplate = "emailTemplate";
    public const string CredentialLink = "credentialLink";
}

public record RealtimeNotification(Guid Id, string Type, IReadOnlyDictionary<string, string> Args, string? Path, bool ActionRequired);

public record RealtimeExport(Guid Id, string FileName, long Size, int Hours);

public record RealtimeEntityChange(string Type, string Id, int Version, string? By, DateTime At);

/// <summary>Pushes events to open browsers. It only tells them early: a failure is logged and never fails the action.</summary>
public interface IRealtimePublisher
{
    Task NotificationNewAsync(Guid userId, RealtimeNotification notification);
    Task ExportReadyAsync(Guid userId, RealtimeExport export);
    Task SessionRevokedAsync(IReadOnlyCollection<Guid> sessionIds, string reason, string? by, DateTime at);
    Task PermissionsChangedAsync(IReadOnlyCollection<Guid> userIds, string? by, DateTime at);
    Task EntityChangedAsync(RealtimeEntityChange change);
}
