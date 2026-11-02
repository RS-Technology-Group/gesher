using Gesher.App.Localization;
using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class SettingsPresenterTests
{
    public SettingsPresenterTests() => UiText.UseEnglish();

    [Fact]
    public void AdapterClassSubtitle_ShowsOkWhenComputer()
    {
        SessionStateDto state = new()
        {
            EnrollmentState = "Registered",
            AdapterClass = 0x7c010c,
            AdapterClassIsComputer = true
        };
        string text = SettingsPresenter.AdapterClassSubtitle(state);
        Assert.Contains("0x7c010c", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Computer", text, StringComparison.OrdinalIgnoreCase);
    }
}
