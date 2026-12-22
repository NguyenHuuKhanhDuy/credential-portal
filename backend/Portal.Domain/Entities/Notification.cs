namespace Portal.Domain.Entities;

/// <summary>One notification for one person. Text is rendered by the client from Type and ArgsJson, so it follows the reader's language.</summary>
public class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty;

    /// <summary>String arguments for the message, for example {"actor":"Nguyễn Minh Anh","role":"Kế toán"}.</summary>
    public string ArgsJson { get; set; } = "{}";

    /// <summary>Where the notification leads, relative to the app root. Null means it opens nothing.</summary>
    public string? Path { get; set; }

    /// <summary>False when the person turned off in-app delivery for the type; the row only exists to drive the email.</summary>
    public bool InApp { get; set; } = true;

    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}

public class NotificationPreference
{
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public bool InApp { get; set; } = true;
    public bool Email { get; set; }
}
