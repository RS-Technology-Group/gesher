using Gesher.Core.Devices;
using Gesher.Core.Enrollment;
using Gesher.TestSupport;

namespace Gesher.Application.Tests;

public sealed class PortsSmokeTests
{
    [Fact]
    public async Task FakePorts_SupportEnrollmentFlowMaterial()
    {
        FakeClock clock = new(DateTimeOffset.Parse("2026-10-23T12:00:00Z"));
        FakeSessionMaterialFactory materials = new();
        materials.Enqueue(new SessionCode("482916"), new TemporaryAdapterName("Gesher-7K4Q"));
        InMemoryAdapterNaming naming = new("Test-Laptop");
        InMemoryPhoneRegistrationStore store = new();

        Assert.Equal(DateTimeOffset.Parse("2026-10-23T12:00:00Z"), clock.UtcNow);
        Assert.Equal("482916", materials.CreateSessionCode().Value);
        Assert.Equal("Gesher-7K4Q", materials.CreateTemporaryAdapterName().Value);
        Assert.Equal("Test-Laptop", await naming.GetAliasAsync(CancellationToken.None));
        await naming.SetAliasAsync("Gesher-7K4Q", CancellationToken.None);
        Assert.Equal("Gesher-7K4Q", await naming.GetAliasAsync(CancellationToken.None));

        PhoneRegistration registration = new(DeviceId.FromBondKey("bond"), "iPhone");
        await store.SaveAsync(registration, CancellationToken.None);
        PhoneRegistration? loaded = await store.LoadAsync(CancellationToken.None);
        Assert.NotNull(loaded);
        Assert.Equal(registration.DeviceId, loaded.DeviceId);
    }
}
