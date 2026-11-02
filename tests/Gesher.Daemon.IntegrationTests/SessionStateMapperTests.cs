using Gesher.Application.Authorization;
using Gesher.Application.Enrollment;
using Gesher.Application.Notifications;
using Gesher.Application.Session;
using Gesher.Contracts.V1;
using Gesher.Core.Adapters;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;
using Gesher.Daemon.Session;
using Gesher.TestSupport;

namespace Gesher.Daemon.IntegrationTests;

public sealed class SessionStateMapperTests
{
    [Fact]
    public async Task Capture_ReflectsEnrollmentConnectionAndAdapterClass()
    {
        ExclusivePhoneRegistry registry = new();
        EnrollmentMachine machine = new(registry);
        FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
        FakeSessionMaterialFactory materials = new();
        materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
        InMemoryAdapterNaming naming = new("Notebook");
        InMemoryEnrollmentWindow window = new();
        InMemoryPhoneRegistrationStore store = new();
        EnrollmentService enrollment = new(
            machine,
            registry,
            naming,
            window,
            materials,
            store,
            new InMemoryEnrollmentRecoveryStore(),
            new NullBondManager(),
            clock);
        PhoneSessionState session = new();
        ResourceAuthorizationService authorization = new([]);
        SessionStateMapper mapper = new(
            enrollment,
            session,
            authorization,
            new ContactBook(),
            new MessageInbox(),
            new AncsNotificationService(new NotificationInbox(), new AppCatalog()),
            new FixedAdapterClassReader(new AdapterClass(AdapterClass.RecommendedComputerLaptop)));

        await enrollment.RequestConnectAsync(CancellationToken.None);
        await enrollment.AcceptConsentAndOpenWindowAsync(CancellationToken.None);
        session.SetConnected(true);
        await mapper.RefreshAdapterClassAsync(CancellationToken.None);

        SessionStateDto dto = mapper.Capture();

        Assert.Equal("WindowOpen", dto.EnrollmentState);
        Assert.Equal("Gesher-7K4Q", dto.TemporaryAdapterName);
        Assert.Equal("482916", dto.SessionCode);
        Assert.True(dto.PhoneConnected);
        Assert.True(dto.AdapterClassIsComputer);
        Assert.Equal(AdapterClass.RecommendedComputerLaptop, dto.AdapterClass);
        Assert.Equal(120, dto.WindowSecondsRemaining);
    }
}
