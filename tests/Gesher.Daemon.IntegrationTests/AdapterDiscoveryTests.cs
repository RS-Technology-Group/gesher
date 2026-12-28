using Gesher.Bluetooth;

namespace Gesher.Daemon.IntegrationTests;

public sealed class AdapterDiscoveryTests
{
    [Fact]
    public void UsesAvailableAdapterWhenIndexChanged() =>
        Assert.Equal("/org/bluez/hci1", BluezDeviceInventory.SelectAdapter(["/org/bluez/hci1"]));

    [Fact]
    public void PreservesDefaultRegardlessOfEnumerationOrder() =>
        Assert.Equal("/org/bluez/hci0", BluezDeviceInventory.SelectAdapter(["/org/bluez/hci1", "/org/bluez/hci0"]));

    [Fact]
    public void MissingAdapterDoesNotInventAPath() =>
        Assert.Null(BluezDeviceInventory.SelectAdapter([]));
}
