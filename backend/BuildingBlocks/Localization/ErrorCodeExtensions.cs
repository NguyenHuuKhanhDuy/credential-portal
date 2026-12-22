namespace BuildingBlocks.Localization;

public static class ErrorCodeExtensions
{
    /// <summary>Stable error codes (enum name = errorMessageCode). Each code needs a VI and EN translation in Messages.resx.</summary>
    public static string Code(this Enum value)
    {
        return value.ToString();
    }

    public static string Localize(this Enum value)
    {
        var key = value.ToString();
        return LocalizationAccessor.Current?.Localize(key) ?? key;
    }
}
