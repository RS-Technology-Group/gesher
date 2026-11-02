using Gesher.Application.Enrollment;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Enrollment;

public sealed class EnrollmentServiceTests
{
    [Fact]
    public async Task AcceptConsentAndOpenWindow_AppliesTemporaryAlias_AndOpensWindow()
    {
        EnrollmentFixture fixture = EnrollmentFixture.Create();

        Assert.True(await fixture.Service.RequestConnectAsync(CancellationToken.None));
        Assert.True(await fixture.Service.AcceptConsentAndOpenWindowAsync(CancellationToken.None));

        Assert.Equal(EnrollmentState.WindowOpen, fixture.Service.State);
        Assert.Equal("Gesher-7K4Q", fixture.Naming.Alias);
        Assert.True(fixture.Window.IsOpen);
        Assert.Equal("482916", fixture.Service.SessionCode!.Value);
    }

    [Fact]
    public async Task ExpireIfDue_RestoresOriginalAlias_AndClosesWindow()
    {
        EnrollmentFixture fixture = EnrollmentFixture.Create();
        await fixture.Service.RequestConnectAsync(CancellationToken.None);
        await fixture.Service.AcceptConsentAndOpenWindowAsync(CancellationToken.None);

        fixture.Clock.Advance(TimeSpan.FromSeconds(121));
        Assert.True(await fixture.Service.ExpireIfDueAsync(CancellationToken.None));

        Assert.Equal(EnrollmentState.Idle, fixture.Service.State);
        Assert.Equal("Test-Laptop", fixture.Naming.Alias);
        Assert.False(fixture.Window.IsOpen);
        Assert.Null(fixture.Service.SessionCode);
    }

    [Fact]
    public async Task ConfirmDevice_PersistsExclusiveRegistration()
    {
        EnrollmentFixture fixture = EnrollmentFixture.Create();
        await fixture.Service.RequestConnectAsync(CancellationToken.None);
        await fixture.Service.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
        DeviceId deviceId = DeviceId.FromBondKey("bond-iphone");

        Assert.True(await fixture.Service.CompletePairingAsync(deviceId, "TestPhone", CancellationToken.None));
        Assert.Equal("Gesher-7K4Q", fixture.Naming.Alias);
        Assert.False(fixture.Window.IsOpen);
        Assert.True(await fixture.Service.ConfirmDeviceAsync(CancellationToken.None));
        Assert.Equal("Test-Laptop", fixture.Naming.Alias);

        PhoneRegistration? stored = await fixture.Store.LoadAsync(CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal(deviceId, stored.DeviceId);
        Assert.Equal(EnrollmentState.Registered, fixture.Service.State);
    }

    [Fact]
    public async Task ForgetPhone_ClearsStore_RemovesBond_AndReturnsToIdle()
    {
        EnrollmentFixture fixture = EnrollmentFixture.Create();
        DeviceId deviceId = DeviceId.FromBondKey("bond");
        await fixture.Service.RequestConnectAsync(CancellationToken.None);
        await fixture.Service.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
        await fixture.Service.CompletePairingAsync(deviceId, "Phone", CancellationToken.None);
        await fixture.Service.ConfirmDeviceAsync(CancellationToken.None);

        Assert.True(await fixture.Service.ForgetPhoneAsync(CancellationToken.None));
        Assert.Null(await fixture.Store.LoadAsync(CancellationToken.None));
        Assert.Equal(EnrollmentState.Idle, fixture.Service.State);
        Assert.Equal(deviceId, fixture.Bonds.LastRemoved);
    }

    [Fact]
    public async Task RecoverAfterCrash_RestoresOriginalAlias_FromRecoveryStore()
    {
        EnrollmentFixture fixture = EnrollmentFixture.Create();
        await fixture.Service.RequestConnectAsync(CancellationToken.None);
        await fixture.Service.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
        Assert.Equal("Gesher-7K4Q", fixture.Naming.Alias);

        EnrollmentService crashed = new(
            new EnrollmentMachine(new ExclusivePhoneRegistry()),
            new ExclusivePhoneRegistry(),
            fixture.Naming,
            fixture.Window,
            new FakeSessionMaterialFactory(),
            fixture.Store,
            fixture.Recovery,
            fixture.Bonds,
            fixture.Clock);

        await crashed.RecoverAfterCrashAsync(CancellationToken.None);

        Assert.Equal("Test-Laptop", fixture.Naming.Alias);
        Assert.False(fixture.Window.IsOpen);
        Assert.Null(await fixture.Recovery.LoadAsync(CancellationToken.None));
    }

    [Fact]
    public async Task LoadRegistration_AdoptsExistingPhone()
    {
        DeviceId deviceId = DeviceId.FromBondKey("bond-existing");
        InMemoryPhoneRegistrationStore store = new();
        await store.SaveAsync(new PhoneRegistration(deviceId, "iPhone"), CancellationToken.None);

        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
        FakeSessionMaterialFactory materials = new();
        EnrollmentService service = new(
            machine,
            registry,
            new InMemoryAdapterNaming("Notebook"),
            new InMemoryEnrollmentWindow(),
            materials,
            store,
            new InMemoryEnrollmentRecoveryStore(),
            new NullBondManager(),
            clock);

        await service.LoadRegistrationAsync(CancellationToken.None);

        Assert.Equal(EnrollmentState.Registered, service.State);
        Assert.True(registry.Accepts(deviceId));
        Assert.False(await service.RequestConnectAsync(CancellationToken.None));
    }

    private sealed class EnrollmentFixture
    {
        private EnrollmentFixture(
            EnrollmentService service,
            InMemoryAdapterNaming naming,
            InMemoryEnrollmentWindow window,
            InMemoryPhoneRegistrationStore store,
            InMemoryEnrollmentRecoveryStore recovery,
            NullBondManager bonds,
            FakeClock clock)
        {
            Service = service;
            Naming = naming;
            Window = window;
            Store = store;
            Recovery = recovery;
            Bonds = bonds;
            Clock = clock;
        }

        public EnrollmentService Service { get; }

        public InMemoryAdapterNaming Naming { get; }

        public InMemoryEnrollmentWindow Window { get; }

        public InMemoryPhoneRegistrationStore Store { get; }

        public InMemoryEnrollmentRecoveryStore Recovery { get; }

        public NullBondManager Bonds { get; }

        public FakeClock Clock { get; }

        public static EnrollmentFixture Create()
        {
            ExclusivePhoneRegistry registry = new();
            EnrollmentMachine machine = new(registry);
            FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
            FakeSessionMaterialFactory materials = new();
            materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
            InMemoryAdapterNaming naming = new("Test-Laptop");
            InMemoryEnrollmentWindow window = new();
            InMemoryPhoneRegistrationStore store = new();
            InMemoryEnrollmentRecoveryStore recovery = new();
            NullBondManager bonds = new();
            EnrollmentService service = new(machine, registry, naming, window, materials, store, recovery, bonds, clock);
            return new EnrollmentFixture(service, naming, window, store, recovery, bonds, clock);
        }
    }
}
