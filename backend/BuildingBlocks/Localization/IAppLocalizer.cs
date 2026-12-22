namespace BuildingBlocks.Localization;

public interface IAppLocalizer
{
    string Localize(string key);
    string Localize(string key, string culture);
    bool TryGet(string key, string culture, out string value);
}
