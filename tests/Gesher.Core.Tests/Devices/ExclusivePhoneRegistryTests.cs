using Gesher.Core.Devices;

namespace Gesher.Core.Tests.Devices;

public sealed class ExclusivePhoneRegistryTests
{
    [Fact]
    public void TryRegister_AcceptsFirst_RejectsSecond()
    {
        ExclusivePhoneRegistry registry = new();
        DeviceId first = DeviceId.FromBondKey("a");
        Assert.True(registry.TryRegister(first, "One"));
        Assert.True(registry.HasRegistration);
        Assert.Equal("One", registry.Current!.DisplayName);
        Assert.False(registry.TryRegister(DeviceId.FromBondKey("b"), "Two"));
        Assert.True(registry.Accepts(first));
        Assert.False(registry.Accepts(DeviceId.FromBondKey("b")));
    }

    [Fact]
    public void Accepts_WhenEmpty_IsFalse()
    {
        ExclusivePhoneRegistry registry = new();
        Assert.False(registry.Accepts(DeviceId.FromBondKey("a")));
    }

    [Fact]
    public void Forget_AndRestore()
    {
        ExclusivePhoneRegistry registry = new();
        PhoneRegistration registration = new(DeviceId.FromBondKey("a"), "Phone");
        registry.Restore(registration);
        Assert.True(registry.Accepts(registration.DeviceId));
        registry.Forget();
        Assert.False(registry.HasRegistration);
        Assert.Throws<ArgumentNullException>(() => registry.Restore(null!));
    }
}
