using System.Text;
using Gesher.App.Localization;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class SessionStatusPresenter
{
    public static string Title(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!string.IsNullOrWhiteSpace(state.RegisteredDisplayName))
        {
            return state.RegisteredDisplayName;
        }

        if (string.Equals(state.EnrollmentState, "Registered", StringComparison.Ordinal))
        {
            return UiText.T("app.name");
        }

        return UiText.T("status.waiting");
    }

    public static string ConnectionLabel(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!string.Equals(state.EnrollmentState, "Registered", StringComparison.Ordinal))
        {
            if (state.WindowSecondsRemaining > 0)
            {
                return UiText.Tf("status.enrollment_window", state.EnrollmentState, state.WindowSecondsRemaining);
            }

            return UiText.Tf("status.enrollment", state.EnrollmentState);
        }

        return state.PhoneConnected ? UiText.T("status.connected") : UiText.T("status.disconnected");
    }

    public static string ContactsSubtitle(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return ServiceSubtitle(state.ContactsAuthorization, state.ContactCount, "status.contacts_ready");
    }

    public static string MessagesSubtitle(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return ServiceSubtitle(state.MessagesAuthorization, state.MessageCount, "status.messages_ready");
    }

    public static string NotificationsSubtitle(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return ServiceSubtitle(
            state.NotificationsAuthorization,
            state.NotificationCount,
            "status.notifications_ready");
    }

    public static string? CallSubtitle(CallStateDto? call)
    {
        if (call is null ||
            string.IsNullOrWhiteSpace(call.Phase) ||
            !IsLiveCallPhase(call.Phase))
        {
            return null;
        }

        string phase = FormatCallPhase(call.Phase);
        string who = string.IsNullOrWhiteSpace(call.DisplayName) ? call.RemoteLabel : call.DisplayName;
        if (!string.IsNullOrWhiteSpace(who))
        {
            return UiText.Tf("status.call_line_who", phase, who);
        }

        return UiText.Tf("status.call_line", phase);
    }

    private static bool IsLiveCallPhase(string phase) =>
        string.Equals(phase, "Ringing", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(phase, "Active", StringComparison.OrdinalIgnoreCase);

    private static string FormatCallPhase(string phase) => phase switch
    {
        "Ringing" => UiText.T("status.call_ringing"),
        "Active" => UiText.T("status.call_active"),
        "Missed" => UiText.T("status.call_missed"),
        "Ended" => UiText.T("status.call_ended"),
        _ => phase
    };

    public static string Description(SessionStateDto state, CallStateDto? call = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!string.Equals(state.EnrollmentState, "Registered", StringComparison.Ordinal))
        {
            return ConnectionLabel(state);
        }

        StringBuilder builder = new();
        builder.Append(ConnectionLabel(state));
        builder.Append('\n');
        builder.Append(UiText.Tf("status.contacts_line", FormatAuth(state.ContactsAuthorization), state.ContactCount));
        builder.Append('\n');
        builder.Append(UiText.Tf("status.messages_line", FormatAuth(state.MessagesAuthorization), state.MessageCount));
        builder.Append('\n');
        builder.Append(UiText.Tf(
            "status.notifications_line",
            FormatAuth(state.NotificationsAuthorization),
            state.NotificationCount));

        string? callLine = CallSubtitle(call);
        if (!string.IsNullOrWhiteSpace(callLine))
        {
            builder.Append('\n');
            builder.Append(callLine);
        }

        string? guidance = Guidance(state);
        if (!string.IsNullOrWhiteSpace(guidance))
        {
            builder.Append("\n\n");
            builder.Append(guidance);
        }

        return builder.ToString();
    }

    public static string? Guidance(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!string.Equals(state.EnrollmentState, "Registered", StringComparison.Ordinal))
        {
            return null;
        }

        List<string> tips = [];
        if (!state.AdapterClassIsComputer)
        {
            tips.Add(UiText.T("guide.adapter_class"));
        }

        if (state.PhoneConnected)
        {
            if (NeedsAuth(state.ContactsAuthorization))
            {
                tips.Add(UiText.T("guide.contacts"));
            }

            if (NeedsAuth(state.MessagesAuthorization))
            {
                tips.Add(UiText.T("guide.messages"));
            }

            if (NeedsAuth(state.NotificationsAuthorization))
            {
                tips.Add(UiText.T("guide.notifications"));
            }
        }

        return tips.Count == 0 ? null : string.Join("\n\n", tips);
    }

    public static string IconName(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!string.Equals(state.EnrollmentState, "Registered", StringComparison.Ordinal))
        {
            return "phone-apple-iphone-symbolic";
        }

        return state.PhoneConnected
            ? "network-wireless-signal-excellent-symbolic"
            : "network-wireless-offline-symbolic";
    }

    private static string ServiceSubtitle(string authorization, int count, string readyKey)
    {
        if (NeedsAuth(authorization))
        {
            return UiText.T("auth.needs");
        }

        if (string.Equals(authorization, "Unavailable", StringComparison.Ordinal))
        {
            return UiText.T("auth.unavailable");
        }

        return UiText.Tf(readyKey, count);
    }

    private static bool NeedsAuth(string value) =>
        string.Equals(value, "NeedsAuthorization", StringComparison.Ordinal);

    private static string FormatAuth(string value) => value switch
    {
        "Authorized" => UiText.T("auth.ok"),
        "NeedsAuthorization" => UiText.T("auth.needs"),
        "Unavailable" => UiText.T("auth.unavailable"),
        _ => value
    };
}
