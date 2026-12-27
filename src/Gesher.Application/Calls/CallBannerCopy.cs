using Gesher.Application.Localization;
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

        return BannerText.UnknownCaller;
    }

    public static string Body(CallPhase phase) => phase switch
    {
        CallPhase.Ringing => BannerText.IncomingCall,
        CallPhase.Active => BannerText.OnCall,
        CallPhase.Missed => BannerText.MissedCall,
        CallPhase.Ended => BannerText.CallEnded,
        _ => string.Empty
    };

    public static string AnswerLabel => BannerText.Answer;

    public static string DeclineLabel(CallPhase phase) =>
        phase == CallPhase.Active ? BannerText.HangUp : BannerText.Decline;

    public static string[] Actions(CallPhase phase) => phase switch
    {
        CallPhase.Ringing => [AnswerAction, AnswerLabel, DeclineAction, DeclineLabel(CallPhase.Ringing)],
        CallPhase.Active => [DeclineAction, DeclineLabel(CallPhase.Active)],
        _ => []
    };

    public static bool IsSticky(CallPhase phase) =>
        phase is CallPhase.Ringing or CallPhase.Active;
}
