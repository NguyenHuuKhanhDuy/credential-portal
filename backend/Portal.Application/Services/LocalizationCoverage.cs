using Portal.Domain.Enums;

namespace Portal.Application.Services;

public static class LocalizationCoverage
{
    /// <summary>Error codes missing a translation for a culture (used by tests).</summary>
    public static IReadOnlyList<string> Missing(ResxAppLocalizer localizer, string culture)
    {
        return Enum.GetNames<ErrorCode>().Where(n => !localizer.TryGet(n, culture, out _)).ToList();
    }
}
