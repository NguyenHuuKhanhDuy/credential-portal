using System.Text.Json;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Settings;

/// <summary>Writes one audit entry per saved group with the fields that changed, in the same shape the entity audit uses.</summary>
public static class SettingsAudit
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task WriteAsync<T>(IAuditWriter audit, string group, T before, T after, string[]? secretFields = null, CancellationToken ct = default)
    {
        var changes = Diff(before, after, secretFields ?? []);
        if (changes.Count == 0)
        {
            return;
        }
        await audit.WriteAsync(AuditAction.Update, "Settings", group, "settings_" + group, changes, ct: ct);
    }

    public static List<object> Diff<T>(T before, T after, string[] secretFields)
    {
        var old = JsonSerializer.SerializeToElement(before, Json);
        var now = JsonSerializer.SerializeToElement(after, Json);
        var list = new List<object>();
        foreach (var property in now.EnumerateObject())
        {
            var previous = old.TryGetProperty(property.Name, out var p) ? p : default;
            var oldText = previous.ValueKind == JsonValueKind.Undefined ? null : previous.ToString();
            var newText = property.Value.ToString();
            if (oldText == newText)
            {
                continue;
            }
            var secret = secretFields.Contains(property.Name, StringComparer.OrdinalIgnoreCase);
            list.Add(new { field = property.Name, old = secret ? null : oldText, @new = secret ? null : newText, secret });
        }
        return list;
    }
}
