using Gesher.App.Localization;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class SessionPhoneActionsPresenter
{
    public static bool IsRegistered(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return string.Equals(state.EnrollmentState, "Registered", StringComparison.Ordinal);
    }

    public static bool ShowDisconnect(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return IsRegistered(state) && state.PhoneConnected;
    }

    public static bool ShowReconnect(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return IsRegistered(state) && !state.PhoneConnected;
    }

    public static string PrimaryActionLabel(SessionStateDto state) =>
        ShowDisconnect(state) ? "action.disconnect" : "action.connect";

    public static string PhoneLabel(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return string.IsNullOrWhiteSpace(state.RegisteredDisplayName)
            ? "iPhone"
            : state.RegisteredDisplayName.Trim();
    }

    public static string ForgetHeading(SessionStateDto state) =>
        UiText.Tf("phone.forget_heading", PhoneLabel(state));

    public static string ForgetBody(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return UiText.T("phone.forget_body");
    }

    public static string DisconnectTooltip(SessionStateDto state) =>
        state.PhoneConnected
            ? UiText.T("phone.disconnect_tip")
            : UiText.T("phone.reconnect_tip");
}
