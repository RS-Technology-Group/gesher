using System.Globalization;

namespace Gesher.App.Localization;

public static class UiText
{
    private static IReadOnlyDictionary<string, string> _map = Catalogs.English;

    public static string Language { get; private set; } = "en";

    public static void UseCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        string language = culture.TwoLetterISOLanguageName;
        if (string.Equals(language, "pt", StringComparison.OrdinalIgnoreCase))
        {
            Language = "pt";
            _map = Catalogs.Portuguese;
            return;
        }

        Language = "en";
        _map = Catalogs.English;
    }

    public static void UseEnglish() => UseCulture(CultureInfo.GetCultureInfo("en"));

    public static string T(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _map.TryGetValue(key, out string? value) ? value : key;
    }

    public static string Tf(string key, params object[] args)
    {
        string template = T(key);
        return args.Length == 0 ? template : string.Format(CultureInfo.CurrentCulture, template, args);
    }
}
