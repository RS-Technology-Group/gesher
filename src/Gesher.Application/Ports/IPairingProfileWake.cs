using Gesher.Core.Devices;

namespace Gesher.Application.Ports;

public interface IPairingProfileWake
{
    Task WakeAsync(DeviceId deviceId, CancellationToken cancellationToken);
}

public sealed class NullPairingProfileWake : IPairingProfileWake
{
    public static NullPairingProfileWake Instance { get; } = new();

    public Task WakeAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
