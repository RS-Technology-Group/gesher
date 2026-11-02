using Gesher.App.Localization;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class SettingsPresenter
{
    public static string AdapterClassSubtitle(SessionStateDto? state)
    {
        if (state is null)
        {
            return UiText.T("settings.adapter_unknown");
        }

        string hex = $"0x{state.AdapterClass:x}";
        return state.AdapterClassIsComputer
            ? UiText.Tf("settings.adapter_ok", hex)
            : UiText.Tf("settings.adapter_bad", hex);
    }
}
