using Gesher.App.Localization;
using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tray;

public enum TrayCommand
{
    None,
    Open,
    TogglePhone,
    Settings,
    Quit
}

public sealed record TrayMenuItem(int Id, string Label, TrayCommand Command, bool Enabled = true)
{
    public bool IsSeparator => Label.Length == 0;
}

/// <summary>Menu content. It never includes the phone name.</summary>
public static class TrayMenu
{
    public static string StatusLabel(SessionStateDto? state) =>
        UiText.T(state?.PhoneConnected == true ? "status.connected" : "status.disconnected");

    public static IReadOnlyList<TrayMenuItem> Build(SessionStateDto? state) =>
    [
        new(1, StatusLabel(state), TrayCommand.None, Enabled: false),
        new(2, string.Empty, TrayCommand.None),
        new(3, UiText.T("tray.open"), TrayCommand.Open),
        new(
            4,
            UiText.T(state is null ? "action.connect" : SessionPhoneActionsPresenter.PrimaryActionLabel(state)),
            TrayCommand.TogglePhone,
            Enabled: state is not null),
        new(5, UiText.T("settings.title"), TrayCommand.Settings),
        new(6, string.Empty, TrayCommand.None),
        new(7, UiText.T("settings.quit"), TrayCommand.Quit)
    ];
}
