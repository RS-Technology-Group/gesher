using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class EnrollmentPresenterTests
{
    [Theory]
    [InlineData("Idle", EnrollmentPresenter.Mode.Waiting)]
    [InlineData("ConsentRequired", EnrollmentPresenter.Mode.Consent)]
    [InlineData("WindowOpen", EnrollmentPresenter.Mode.PairingWindow)]
    [InlineData("AwaitingConfirmation", EnrollmentPresenter.Mode.ConfirmDevice)]
    [InlineData("Registered", EnrollmentPresenter.Mode.None)]
    public void ResolveMode_MapsEnrollmentState(string state, EnrollmentPresenter.Mode expected)
    {
        Assert.Equal(expected, EnrollmentPresenter.ResolveMode(State(state)));
    }

    [Fact]
    public void FormatSessionCode_GroupsSixDigits()
    {
        Assert.Equal("482 916", EnrollmentPresenter.FormatSessionCode("482916"));
        Assert.Equal("----", EnrollmentPresenter.FormatSessionCode(null));
    }

    [Fact]
    public void FormatWindowRemaining_UsesMinutesWhenNeeded()
    {
        Assert.Equal("2:00 left", EnrollmentPresenter.FormatWindowRemaining(120));
        Assert.Equal("45s left", EnrollmentPresenter.FormatWindowRemaining(45));
        Assert.Equal("Window closed", EnrollmentPresenter.FormatWindowRemaining(0));
    }

    [Fact]
    public void PairingInstructions_IncludeNameAndNoScanWarning()
    {
        string text = EnrollmentPresenter.PairingInstructions(State(
            "WindowOpen",
            temporaryName: "Gesher-7K4Q",
            sessionCode: "482916"));
        Assert.Contains("Gesher-7K4Q", text, StringComparison.Ordinal);
        Assert.Contains("Do not scan", text, StringComparison.OrdinalIgnoreCase);
    }

    private static SessionStateDto State(
        string enrollment,
        string? temporaryName = null,
        string? sessionCode = null) =>
        new()
        {
            EnrollmentState = enrollment,
            TemporaryAdapterName = temporaryName,
            SessionCode = sessionCode,
            PhoneConnected = false
        };
}
