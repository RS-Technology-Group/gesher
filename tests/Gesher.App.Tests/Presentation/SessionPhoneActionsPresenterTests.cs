using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class SessionPhoneActionsPresenterTests
{
    [Fact]
    public void ShowDisconnect_OnlyWhenRegisteredAndConnected()
    {
        Assert.True(SessionPhoneActionsPresenter.ShowDisconnect(State("Registered", "TestPhone", connected: true)));
        Assert.False(SessionPhoneActionsPresenter.ShowDisconnect(State("Registered", "TestPhone", connected: false)));
        Assert.False(SessionPhoneActionsPresenter.ShowDisconnect(State("Idle", null, connected: false)));
        Assert.False(SessionPhoneActionsPresenter.ShowDisconnect(State("WindowOpen", null, connected: false)));
    }

    [Fact]
    public void ShowReconnect_WhenRegisteredAndDisconnected()
    {
        Assert.True(SessionPhoneActionsPresenter.ShowReconnect(State("Registered", "TestPhone", connected: false)));
        Assert.False(SessionPhoneActionsPresenter.ShowReconnect(State("Registered", "TestPhone", connected: true)));
        Assert.False(SessionPhoneActionsPresenter.ShowReconnect(State("Idle", null, connected: false)));
    }

    [Fact]
    public void ForgetCopy_UsesPhoneName()
    {
        SessionStateDto state = State("Registered", "TestPhone", connected: true);
        Assert.Equal("Forget TestPhone?", SessionPhoneActionsPresenter.ForgetHeading(state));
        Assert.Contains("pair again", SessionPhoneActionsPresenter.ForgetBody(state), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Disconnect only", SessionPhoneActionsPresenter.ForgetBody(state), StringComparison.Ordinal);
    }

    private static SessionStateDto State(string enrollment, string? name, bool connected) => new()
    {
        EnrollmentState = enrollment,
        RegisteredDisplayName = name,
        PhoneConnected = connected
    };
}
