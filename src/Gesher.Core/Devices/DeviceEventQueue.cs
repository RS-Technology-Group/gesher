using System.Threading.Channels;

namespace Gesher.Core.Devices;

public sealed class DeviceEventQueue
{
    private readonly Channel<DeviceEvent> _channel;
    private readonly int _capacity;

    public DeviceEventQueue(int capacity = 256)
    {
        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _capacity = capacity;
        _channel = Channel.CreateBounded<DeviceEvent>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public int Capacity => _capacity;

    public bool TryEnqueue(DeviceEvent deviceEvent)
    {
        ArgumentNullException.ThrowIfNull(deviceEvent);
        return _channel.Writer.TryWrite(deviceEvent);
    }

    public ValueTask<DeviceEvent> DequeueAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAsync(cancellationToken);

    public bool TryDequeue(out DeviceEvent? deviceEvent)
    {
        if (_channel.Reader.TryRead(out DeviceEvent? read))
        {
            deviceEvent = read;
            return true;
        }

        deviceEvent = null;
        return false;
    }
}
