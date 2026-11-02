using Gesher.Core.Calls;

namespace Gesher.Application.Calls;

public static class CallBannerCopy
{
    public const string AnswerAction = "answer";
    public const string DeclineAction = "reject";

    public static string CallerLabel(PhoneCall call)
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

        return "Unknown caller";
    }

    public static string Body(CallPhase phase) => phase switch
    {
        CallPhase.Ringing => "Incoming call",
        CallPhase.Active => "On call",
        CallPhase.Missed => "Missed call",
        CallPhase.Ended => "Call ended",
        _ => string.Empty
    };

    public static string AnswerLabel => "Answer";

    public static string DeclineLabel(CallPhase phase) =>
        phase == CallPhase.Active ? "Hang up" : "Decline";

    public static string[] Actions(CallPhase phase) => phase switch
    {
        CallPhase.Ringing => [AnswerAction, AnswerLabel, DeclineAction, DeclineLabel(CallPhase.Ringing)],
        CallPhase.Active => [DeclineAction, DeclineLabel(CallPhase.Active)],
        _ => []
    };

    public static bool IsSticky(CallPhase phase) =>
        phase is CallPhase.Ringing or CallPhase.Active;
}
