using Gesher.Bluetooth;
using Gesher.Daemon.IntegrationTests.FakeBluez;
using Gesher.TestSupport;

namespace Gesher.Daemon.IntegrationTests;

public sealed class AdapterDiscoveryTests
{
    [Fact]
    public async Task ReadsAdapterAliasOnPrivateBusWhenHciZeroIsAbsent()
    {
        await using var bus = await PrivateDBusDaemon.StartAsync(CancellationToken.None);
        await using var bluez = new FakeBluezService(bus.Address, "/org/bluez/hci1");
        await bluez.StartAsync(CancellationToken.None);
        await using var connection = new BluezSystemConnection(bus.Address);
        await connection.ConnectAsync();

        string? path = await new BluezDeviceInventory(connection).FindAdapterAsync();
        Assert.NotNull(path);
        Assert.Equal("/org/bluez/hci1", path);
        var naming = new BluezAdapterNaming(connection, path);
        Assert.Equal("Test-Notebook", await naming.GetAliasAsync(CancellationToken.None));
    }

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
