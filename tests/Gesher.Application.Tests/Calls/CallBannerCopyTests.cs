using Gesher.Application.Calls;
using Gesher.Core.Calls;

namespace Gesher.Application.Tests.Calls;

public sealed class CallBannerCopyTests
{
    [Fact]
    public void CallerLabel_PrefersDisplayName()
    {
        PhoneCall call = new(CallPhase.Ringing, 1, "+1555", "Ada", DateTimeOffset.UtcNow);
        Assert.Equal("Ada", CallBannerCopy.CallerLabel(call));
        Assert.Equal(
            "+1555",
            CallBannerCopy.CallerLabel(new(CallPhase.Ringing, 1, "+1555", "", DateTimeOffset.UtcNow)));
        Assert.Equal(
            "Unknown caller",
            CallBannerCopy.CallerLabel(new(CallPhase.Ringing, 1, "", "", DateTimeOffset.UtcNow)));
    }

    [Fact]
    public void Ringing_MatchesAppButtons()
    {
        Assert.Equal("Incoming call", CallBannerCopy.Body(CallPhase.Ringing));
        Assert.Equal(
            ["answer", "Answer", "reject", "Decline"],
            CallBannerCopy.Actions(CallPhase.Ringing));
        Assert.True(CallBannerCopy.IsSticky(CallPhase.Ringing));
    }

    [Fact]
    public void Active_UsesHangUpLikeApp()
    {
        Assert.Equal("On call", CallBannerCopy.Body(CallPhase.Active));
        Assert.Equal("Hang up", CallBannerCopy.DeclineLabel(CallPhase.Active));
        Assert.Equal(
            ["reject", "Hang up"],
            CallBannerCopy.Actions(CallPhase.Active));
    }

    [Fact]
    public void Missed_HasNoActions()
    {
        Assert.Equal("Missed call", CallBannerCopy.Body(CallPhase.Missed));
        Assert.Empty(CallBannerCopy.Actions(CallPhase.Missed));
        Assert.False(CallBannerCopy.IsSticky(CallPhase.Missed));
    }
}
