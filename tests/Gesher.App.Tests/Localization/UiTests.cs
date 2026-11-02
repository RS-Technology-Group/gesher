using System.Globalization;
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
}
