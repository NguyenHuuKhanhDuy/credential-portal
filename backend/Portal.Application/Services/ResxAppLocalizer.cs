using System.Globalization;
using System.Resources;
using BuildingBlocks.Localization;
using Portal.Application.Resources;

namespace Portal.Application.Services;

public class ResxAppLocalizer : IAppLocalizer
{
    private static readonly ResourceManager Manager = new("Portal.Application.Resources.Messages", typeof(Messages).Assembly);

    public string Localize(string key)
    {
        return Localize(key, CultureInfo.CurrentUICulture.Name);
    }

    public string Localize(string key, string culture)
    {
        return TryGet(key, culture, out var v) ? v : key;
    }

    public bool TryGet(string key, string culture, out string value)
    {
        try
        {
            var ci = string.IsNullOrWhiteSpace(culture) ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(culture);
            var found = Manager.GetString(key, ci);
            value = found ?? key;
            return found != null;
        }
        catch (CultureNotFoundException)
        {
            var found = Manager.GetString(key, CultureInfo.InvariantCulture);
            value = found ?? key;
            return found != null;
        }
    }
}
