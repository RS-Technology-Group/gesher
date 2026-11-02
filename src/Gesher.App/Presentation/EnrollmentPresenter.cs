using Gesher.App.Localization;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class EnrollmentPresenter
{
    public enum Mode
    {
        None,
        Waiting,
        Consent,
        PairingWindow,
        ConfirmDevice
    }

    public static Mode ResolveMode(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.EnrollmentState switch
        {
            "ConsentRequired" => Mode.Consent,
            "WindowOpen" => Mode.PairingWindow,
            "AwaitingConfirmation" => Mode.ConfirmDevice,
            "Registered" => Mode.None,
            _ => Mode.Waiting
        };
    }

    public static bool ShowEnrollmentShell(SessionStateDto state) =>
        ResolveMode(state) is not Mode.None;

    public static string Title(Mode mode) => mode switch
    {
        Mode.Waiting => UiText.T("enroll.waiting"),
        Mode.Consent => UiText.T("enroll.consent"),
        Mode.PairingWindow => UiText.T("enroll.pairing"),
        Mode.ConfirmDevice => UiText.T("enroll.confirm"),
        _ => UiText.T("app.name")
    };

    public static string ConsentBody() => UiText.T("enroll.consent_body");

    public static string PairingInstructions(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        string name = string.IsNullOrWhiteSpace(state.TemporaryAdapterName)
            ? UiText.T("app.name")
            : state.TemporaryAdapterName.Trim();
        return UiText.Tf("enroll.pairing_body", name);
    }

    public static string FormatSessionCode(string? sessionCode)
    {
        if (string.IsNullOrWhiteSpace(sessionCode))
        {
            return "----";
        }

        string digits = sessionCode.Trim();
        if (digits.Length == 6)
        {
            return $"{digits[..3]} {digits[3..]}";
        }

        return digits;
    }

    public static string FormatWindowRemaining(int seconds)
    {
        if (seconds <= 0)
        {
            return UiText.T("enroll.window_closed");
        }

        int minutes = seconds / 60;
        int rem = seconds % 60;
        return minutes > 0
            ? UiText.Tf("enroll.window_mmss", minutes, rem)
            : UiText.Tf("enroll.window_left", seconds);
    }

    public static string ConfirmBody(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        string name = string.IsNullOrWhiteSpace(state.PendingDisplayName)
            ? UiText.T("enroll.unknown_iphone")
            : state.PendingDisplayName.Trim();
        return UiText.Tf("enroll.confirm_body", name);
    }
}
