using Portal.Domain.Entities;

namespace Portal.Application.Features.Notifications;

/// <summary>Plain text for the email copy of a notification, from the template row. The app renders its own text from the same type and arguments.</summary>
public static class NotificationText
{
    public static (string Subject, string Text) Build(NotificationTemplate? template, string type, IReadOnlyDictionary<string, string> args, string language)
    {
        if (template is null)
        {
            return ("Notification", type);
        }

        var text = template.Body.Localize(language);
        foreach (var pair in args)
        {
            text = text.Replace("{" + pair.Key + "}", pair.Value, StringComparison.Ordinal);
        }
        return (template.Subject.Localize(language), text);
    }
}
