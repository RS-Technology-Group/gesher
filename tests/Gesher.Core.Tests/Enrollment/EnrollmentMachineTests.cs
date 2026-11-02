using Gesher.Core.Devices;
using Gesher.Core.Enrollment;

namespace Gesher.Core.Tests.Enrollment;

public sealed class EnrollmentMachineTests
{
    [Fact]
    public void RequestConnect_FromIdle_MovesToConsent()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);

        Assert.True(machine.Apply(EnrollmentEvent.RequestConnect));
        Assert.Equal(EnrollmentState.ConsentRequired, machine.State);
    }

    [Fact]
    public void RequestConnect_WhenAlreadyRegistered_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        registry.TryRegister(DeviceId.FromBondKey("bond-a"), "iPhone");
        EnrollmentMachine machine = new(registry);

        Assert.False(machine.Apply(EnrollmentEvent.RequestConnect));
        Assert.Equal(EnrollmentState.Registered, machine.State);
    }

    [Fact]
    public void RequestConnect_WhenNotIdle_Fails()
    {
        EnrollmentMachine machine = OpenWindow();
        Assert.False(machine.Apply(EnrollmentEvent.RequestConnect));
    }

    [Fact]
    public void AcceptConsent_WhenNotConsentRequired_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply(EnrollmentEvent.AcceptConsent));
    }

    [Fact]
    public void BeginWindow_AfterConsent_StoresTemporaryMaterial()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        machine.Apply(EnrollmentEvent.RequestConnect);
        machine.Apply(EnrollmentEvent.AcceptConsent);

        Assert.True(machine.BeginWindow(
            "Test-Laptop",
            new SessionCode("482916"),
            new TemporaryAdapterName("Gesher-7K4Q")));

        Assert.Equal(EnrollmentState.WindowOpen, machine.State);
        Assert.Equal("482916", machine.SessionCode!.Value);
        Assert.Equal("Gesher-7K4Q", machine.TemporaryName!.Value);
        Assert.Equal("Test-Laptop", machine.OriginalAdapterName);
    }

    [Fact]
    public void BeginWindow_WhenNotConsentRequired_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.BeginWindow(
            "Notebook",
            new SessionCode("482916"),
            new TemporaryAdapterName("Gesher-7K4Q")));
    }

    [Fact]
    public void Expire_ClosesWindow_AndClearsSecrets()
    {
        EnrollmentMachine machine = OpenWindow();

        Assert.True(machine.Apply(EnrollmentEvent.Expire));
        Assert.Equal(EnrollmentState.Idle, machine.State);
        Assert.Null(machine.SessionCode);
        Assert.Null(machine.TemporaryName);
    }

    [Fact]
    public void Expire_WhenNotWindowOpen_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply(EnrollmentEvent.Expire));
    }

    [Fact]
    public void Cancel_FromConsentWindowAndConfirmation_ReturnsToIdle()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        machine.Apply(EnrollmentEvent.RequestConnect);
        Assert.True(machine.Apply(EnrollmentEvent.Cancel));
        Assert.Equal(EnrollmentState.Idle, machine.State);

        machine = OpenWindow();
        Assert.True(machine.Apply(EnrollmentEvent.Cancel));
        Assert.Equal(EnrollmentState.Idle, machine.State);

        machine = OpenWindow();
        machine.CompletePairing(DeviceId.FromBondKey("bond"), "Phone");
        Assert.True(machine.Apply(EnrollmentEvent.Cancel));
        Assert.Equal(EnrollmentState.Idle, machine.State);
        Assert.Null(machine.PendingDisplayName);
    }

    [Fact]
    public void Cancel_WhenIdle_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply(EnrollmentEvent.Cancel));
    }

    [Fact]
    public void CompletePairing_ThenConfirm_RegistersExclusivePhone()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        machine.Apply(EnrollmentEvent.RequestConnect);
        machine.Apply(EnrollmentEvent.AcceptConsent);
        machine.BeginWindow("Test-Laptop", new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
        DeviceId deviceId = DeviceId.FromBondKey("bond-iphone");

        Assert.True(machine.CompletePairing(deviceId, "TestPhone"));
        Assert.Equal(EnrollmentState.AwaitingConfirmation, machine.State);
        Assert.Null(machine.SessionCode);
        Assert.Equal("TestPhone", machine.PendingDisplayName);
        Assert.True(machine.Apply(EnrollmentEvent.ConfirmDevice));
        Assert.Equal(EnrollmentState.Registered, machine.State);
        Assert.True(registry.Accepts(deviceId));
        Assert.False(registry.Accepts(DeviceId.FromBondKey("bond-other")));
    }

    [Fact]
    public void CompletePairing_WhenNotWindowOpen_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.CompletePairing(DeviceId.FromBondKey("bond"), "Phone"));
    }

    [Fact]
    public void ConfirmDevice_WhenNotAwaiting_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply(EnrollmentEvent.ConfirmDevice));
    }

    [Fact]
    public void ConfirmDevice_WhenRegistryAlreadyOccupied_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        machine.Apply(EnrollmentEvent.RequestConnect);
        machine.Apply(EnrollmentEvent.AcceptConsent);
        machine.BeginWindow("Notebook", new SessionCode("111111"), new TemporaryAdapterName("Gesher-AAAA"));
        machine.CompletePairing(DeviceId.FromBondKey("bond"), "Phone");
        registry.TryRegister(DeviceId.FromBondKey("other"), "Other");
        Assert.False(machine.Apply(EnrollmentEvent.ConfirmDevice));
        Assert.Equal(EnrollmentState.AwaitingConfirmation, machine.State);
    }

    [Fact]
    public void RejectDevice_ClearsPending()
    {
        EnrollmentMachine machine = OpenWindow();
        machine.CompletePairing(DeviceId.FromBondKey("bond"), "Phone");
        Assert.True(machine.Apply(EnrollmentEvent.RejectDevice));
        Assert.Equal(EnrollmentState.Idle, machine.State);
        Assert.Null(machine.PendingDisplayName);
    }

    [Fact]
    public void RejectDevice_WhenNotAwaiting_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply(EnrollmentEvent.RejectDevice));
    }

    [Fact]
    public void PairingCompletedEvent_IsNoOp()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply(EnrollmentEvent.PairingCompleted));
    }

    [Fact]
    public void UnknownEvent_ReturnsFalse()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply((EnrollmentEvent)999));
    }

    [Fact]
    public void SecondPairingAttempt_WhileRegistered_IsRejectedByRegistry()
    {
        ExclusivePhoneRegistry registry = new();
        DeviceId first = DeviceId.FromBondKey("bond-1");
        registry.TryRegister(first, "Phone A");

        Assert.False(registry.TryRegister(DeviceId.FromBondKey("bond-2"), "Phone B"));
        Assert.True(registry.Accepts(first));
    }

    [Fact]
    public void ForgetPhone_ClearsRegistration()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        machine.Apply(EnrollmentEvent.RequestConnect);
        machine.Apply(EnrollmentEvent.AcceptConsent);
        machine.BeginWindow("Notebook", new SessionCode("111111"), new TemporaryAdapterName("Gesher-AAAA"));
        machine.CompletePairing(DeviceId.FromBondKey("bond"), "Phone");
        machine.Apply(EnrollmentEvent.ConfirmDevice);

        Assert.True(machine.Apply(EnrollmentEvent.ForgetPhone));
        Assert.Equal(EnrollmentState.Idle, machine.State);
        Assert.False(registry.HasRegistration);
    }

    [Fact]
    public void ForgetPhone_WhenIdleWithoutRegistration_Fails()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        Assert.False(machine.Apply(EnrollmentEvent.ForgetPhone));
    }

    [Fact]
    public void ForgetPhone_WhenRegistryHasEntry_ClearsEvenFromIdleState()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        registry.Restore(new PhoneRegistration(DeviceId.FromBondKey("bond"), "Phone"));
        Assert.True(machine.Apply(EnrollmentEvent.ForgetPhone));
        Assert.False(registry.HasRegistration);
        Assert.Equal(EnrollmentState.Idle, machine.State);
    }

    [Fact]
    public void AdoptExistingRegistration_SetsRegistered_WhenRegistryOccupied()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        registry.TryRegister(DeviceId.FromBondKey("bond"), "Phone");
        machine.AdoptExistingRegistration();
        Assert.Equal(EnrollmentState.Registered, machine.State);
    }

    [Fact]
    public void AdoptExistingRegistration_NoOp_WhenEmpty()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        machine.AdoptExistingRegistration();
        Assert.Equal(EnrollmentState.Idle, machine.State);
    }

    private static EnrollmentMachine OpenWindow()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        machine.Apply(EnrollmentEvent.RequestConnect);
        machine.Apply(EnrollmentEvent.AcceptConsent);
        machine.BeginWindow("Notebook", new SessionCode("999999"), new TemporaryAdapterName("Gesher-TEST"));
        return machine;
    }
}
