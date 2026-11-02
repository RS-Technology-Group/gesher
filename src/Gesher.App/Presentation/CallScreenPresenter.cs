using Gesher.App.Localization;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class CallScreenPresenter
{
    public static bool IsVisible(CallStateDto? call)
    {
        if (call is null)
        {
            return false;
        }

        return IsRinging(call) || IsActive(call);
    }

    public static bool IsRinging(CallStateDto call) =>
        string.Equals(call.Phase, "Ringing", StringComparison.OrdinalIgnoreCase);

    public static bool IsActive(CallStateDto call) =>
        string.Equals(call.Phase, "Active", StringComparison.OrdinalIgnoreCase);

    public static string PrimaryLabel(CallStateDto call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (!string.IsNullOrWhiteSpace(call.DisplayName))
        {
            return call.DisplayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(call.RemoteLabel))
        {
            return call.RemoteLabel.Trim();
        }

        return UiText.T("call.unknown");
    }

    public static string SecondaryLabel(CallStateDto call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (!string.IsNullOrWhiteSpace(call.DisplayName) &&
            !string.IsNullOrWhiteSpace(call.RemoteLabel) &&
            !string.Equals(call.DisplayName.Trim(), call.RemoteLabel.Trim(), StringComparison.Ordinal))
        {
            return call.RemoteLabel.Trim();
        }

        return string.Empty;
    }

    public static string StatusText(CallStateDto call, TimeSpan? activeElapsed)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (IsRinging(call))
        {
            return UiText.T("call.incoming");
        }

        if (IsActive(call))
        {
            string duration = FormatDuration(activeElapsed ?? TimeSpan.Zero);
            return string.IsNullOrWhiteSpace(duration) ? UiText.T("call.on_call") : duration;
        }

        if (string.Equals(call.Phase, "Missed", StringComparison.OrdinalIgnoreCase))
        {
            return UiText.T("call.missed");
        }

        if (string.Equals(call.Phase, "Ended", StringComparison.OrdinalIgnoreCase))
        {
            return UiText.T("call.ended");
        }

        return string.Empty;
    }

    public static bool ShowAnswer(CallStateDto call) => IsRinging(call);

    public static bool ShowDecline(CallStateDto call) => IsRinging(call) || IsActive(call);

    public static bool CanMinimize(CallStateDto call) => IsActive(call);

    public static bool ShouldForceFullScreen(CallStateDto call) => IsRinging(call);

    public static string BannerText(CallStateDto call, TimeSpan? activeElapsed)
    {
        ArgumentNullException.ThrowIfNull(call);
        string who = PrimaryLabel(call);
        string duration = FormatDuration(activeElapsed ?? TimeSpan.Zero);
        return UiText.Tf("call.banner", who, duration);
    }

    public static string AnswerLabel => UiText.T("call.answer");

    public static string DeclineLabel(CallStateDto call) =>
        IsActive(call) ? UiText.T("call.hang_up") : UiText.T("call.decline");

    public static string FormatDuration(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            elapsed = TimeSpan.Zero;
        }

        int totalSeconds = (int)elapsed.TotalSeconds;
        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;
        return hours > 0
            ? $"{hours}:{minutes:D2}:{seconds:D2}"
            : $"{minutes:D2}:{seconds:D2}";
    }

    public static DateTimeOffset? ActiveSince(CallStateDto call, DateTimeOffset? previousSince, string? previousPhase)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (!IsActive(call))
        {
            return null;
        }

        if (previousSince is not null &&
            string.Equals(previousPhase, "Active", StringComparison.OrdinalIgnoreCase))
        {
            return previousSince;
        }

        return call.UpdatedAt == default ? DateTimeOffset.Now : call.UpdatedAt;
    }
}
