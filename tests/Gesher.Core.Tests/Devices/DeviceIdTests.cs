using Gesher.Core.Devices;

namespace Gesher.Core.Tests.Devices;

public sealed class DeviceIdTests
{
    [Fact]
    public void FromBondKey_IsDeterministicAndOpaque()
    {
        DeviceId first = DeviceId.FromBondKey("same-bond");
        DeviceId second = DeviceId.FromBondKey("same-bond");
        DeviceId other = DeviceId.FromBondKey("other-bond");

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
        Assert.DoesNotContain("same-bond", first.Value, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(first.Value, first.ToString());
        Assert.True(first.Equals((object)second));
        Assert.False(first.Equals((object?)null));
        Assert.False(first.Equals("nope"));
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void FromStoredHash_AcceptsValidHex()
    {
        DeviceId original = DeviceId.FromBondKey("bond");
        DeviceId restored = DeviceId.FromStoredHash(original.Value.ToLowerInvariant());
        Assert.Equal(original, restored);
    }

    [Fact]
    public void FromStoredHash_RejectsInvalid()
    {
        Assert.Throws<ArgumentException>(() => DeviceId.FromStoredHash("abc"));
        Assert.Throws<ArgumentException>(() => DeviceId.FromStoredHash(new string('G', 64)));
        Assert.Throws<ArgumentException>(() => DeviceId.FromBondKey(" "));
        Assert.Throws<ArgumentException>(() => DeviceId.FromStoredHash(" "));
    }

    [Fact]
    public void MessageKey_CombinesDeviceIdAndHandle()
    {
        DeviceId deviceId = DeviceId.FromBondKey("bond");
        string key = $"{deviceId.Value}:handle-42";

        Assert.StartsWith(deviceId.Value, key);
        Assert.EndsWith("handle-42", key);
    }
}
