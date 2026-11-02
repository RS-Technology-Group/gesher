using Gesher.App.Localization;
using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class CallScreenPresenterTests
{
    private static readonly DateTimeOffset At = new(2026, 10, 23, 18, 30, 0, TimeSpan.Zero);

    public CallScreenPresenterTests() => UiText.UseEnglish();

    [Fact]
    public void IsVisible_OnlyRingingOrActive()
    {
        Assert.True(CallScreenPresenter.IsVisible(Call("Ringing")));
        Assert.True(CallScreenPresenter.IsVisible(Call("Active")));
        Assert.False(CallScreenPresenter.IsVisible(Call("Idle")));
        Assert.False(CallScreenPresenter.IsVisible(Call("Missed")));
        Assert.False(CallScreenPresenter.IsVisible(null));
    }

    [Fact]
    public void PrimaryLabel_PrefersDisplayName()
    {
        Assert.Equal(
            "Ada",
            CallScreenPresenter.PrimaryLabel(Call("Ringing", displayName: "Ada", remote: "+1555")));
        Assert.Equal(
            "+1555",
            CallScreenPresenter.PrimaryLabel(Call("Ringing", displayName: "", remote: "+1555")));
        Assert.Equal(
            "Unknown caller",
            CallScreenPresenter.PrimaryLabel(Call("Ringing")));
    }

    [Fact]
    public void SecondaryLabel_ShowsNumberWhenNamePresent()
    {
        Assert.Equal(
            "+1555",
            CallScreenPresenter.SecondaryLabel(Call("Ringing", displayName: "Ada", remote: "+1555")));
        Assert.Equal(
            string.Empty,
            CallScreenPresenter.SecondaryLabel(Call("Ringing", displayName: "Ada", remote: "Ada")));
    }

    [Fact]
    public void StatusText_IncomingAndDuration()
    {
        Assert.Equal("Incoming call", CallScreenPresenter.StatusText(Call("Ringing"), null));
        Assert.Equal("01:05", CallScreenPresenter.StatusText(Call("Active"), TimeSpan.FromSeconds(65)));
        Assert.Equal("1:02:03", CallScreenPresenter.StatusText(Call("Active"), TimeSpan.FromSeconds(3723)));
    }

    [Fact]
    public void Actions_DependOnPhase()
    {
        CallStateDto ringing = Call("Ringing");
        CallStateDto active = Call("Active");

        Assert.True(CallScreenPresenter.ShowAnswer(ringing));
        Assert.False(CallScreenPresenter.ShowAnswer(active));
        Assert.Equal("Decline", CallScreenPresenter.DeclineLabel(ringing));
        Assert.Equal("Hang up", CallScreenPresenter.DeclineLabel(active));
    }

    [Fact]
    public void ActiveSince_KeepsClockAcrossUpdates()
    {
        DateTimeOffset first = At;
        DateTimeOffset? kept = CallScreenPresenter.ActiveSince(
            Call("Active", updatedAt: At.AddSeconds(30)),
            previousSince: first,
            previousPhase: "Active");
        Assert.Equal(first, kept);

        DateTimeOffset? started = CallScreenPresenter.ActiveSince(
            Call("Active", updatedAt: At),
            previousSince: null,
            previousPhase: "Ringing");
        Assert.Equal(At, started);
    }

    private static CallStateDto Call(
        string phase,
        string displayName = "",
        string remote = "",
        DateTimeOffset? updatedAt = null) =>
        new()
        {
            Phase = phase,
            DisplayName = displayName,
            RemoteLabel = remote,
            AncsUid = 1,
            UpdatedAt = updatedAt ?? At
        };
}
