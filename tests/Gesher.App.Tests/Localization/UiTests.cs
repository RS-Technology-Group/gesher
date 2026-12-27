using System.Globalization;
using System.Text.RegularExpressions;
using Gesher.App.Localization;

namespace Gesher.App.Tests.Localization;

public sealed class UiTests
{
    public UiTests() => UiText.UseEnglish();

    [Fact]
    public void Portuguese_TranslatesStatusConnected()
    {
        try
        {
            UiText.UseCulture(CultureInfo.GetCultureInfo("pt-BR"));
            Assert.Equal("pt", UiText.Language);
            Assert.Equal("Conectado", UiText.T("status.connected"));
        }
        finally
        {
            UiText.UseEnglish();
        }
    }

    [Fact]
    public void English_IsDefaultForUnknownCulture()
    {
        try
        {
            UiText.UseCulture(CultureInfo.GetCultureInfo("de-DE"));
            Assert.Equal("en", UiText.Language);
            Assert.Equal("Connected", UiText.T("status.connected"));
        }
        finally
        {
            UiText.UseEnglish();
        }
    }

    [Fact]
    public void Catalogs_HaveTheSameKeysAndPlaceholders()
    {
        Assert.Equal(Catalogs.English.Keys.Order(), Catalogs.Portuguese.Keys.Order());
        Assert.All(Catalogs.English, entry => Assert.Equal(
            Placeholders(entry.Value), Placeholders(Catalogs.Portuguese[entry.Key])));
    }

    [Fact]
    public void Sources_UseOnlyKnownTextKeys()
    {
        string source = Path.Combine(RepositoryRoot(), "src", "Gesher.App");
        string[] unknown = Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(path => Regex.Matches(File.ReadAllText(path), "UiText\\.Tf?\\(\\s*\"([^\"]+)\""))
            .Select(match => match.Groups[1].Value)
            .Where(key => !Catalogs.English.ContainsKey(key))
            .ToArray();
        Assert.Empty(unknown);
    }

    private static IEnumerable<string> Placeholders(string text) =>
        Regex.Matches(text, @"\{\d+[^}]*\}").Select(match => match.Value).Order();

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src", "Gesher.App")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
