using Gesher.Core.Devices;

namespace Gesher.Core.Tests.Devices;

public sealed class DeviceEventQueueTests
{
    [Fact]
    public async Task EnqueueAndDequeue_PreservesOrder()
    {
        DeviceEventQueue queue = new(capacity: 8);
        DateTimeOffset now = DateTimeOffset.Parse("2026-10-23T12:00:00Z");

        Assert.True(queue.TryEnqueue(new DeviceEvent(DeviceEventKind.Connected, "AA:BB", "Phone", now)));
        Assert.True(queue.TryEnqueue(new DeviceEvent(DeviceEventKind.ServicesResolved, "AA:BB", "Phone", now)));

        DeviceEvent first = await queue.DequeueAsync(CancellationToken.None);
        DeviceEvent second = await queue.DequeueAsync(CancellationToken.None);

        Assert.Equal(DeviceEventKind.Connected, first.Kind);
        Assert.Equal(DeviceEventKind.ServicesResolved, second.Kind);
    }
}
