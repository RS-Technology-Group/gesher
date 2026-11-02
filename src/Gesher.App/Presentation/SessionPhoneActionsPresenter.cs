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
        $"Forget {PhoneLabel(state)}?";

    public static string ForgetBody(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return "This removes the Gesher registration and the Bluetooth bond for this phone.\n" +
               "You will need to pair again to use Gesher.\n\n" +
               "Disconnect only ends the session and keeps the phone registered.";
    }

    public static string DisconnectTooltip(SessionStateDto state) =>
        state.PhoneConnected
            ? "End the session and clear memory. Keeps this phone registered."
            : "Reconnect this registered phone.";
}
