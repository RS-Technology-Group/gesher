using Gesher.Application.Ports;
using Gesher.Core.Devices;

namespace Gesher.TestSupport;

public sealed class NullBondManager : IBondManager
{
    public DeviceId? LastRemoved { get; private set; }

    public Task RemoveBondAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        LastRemoved = deviceId;
        return Task.CompletedTask;
    }

    public Task<bool> TryAwaitLeBondAsync(DeviceId deviceId, TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        _ = timeout;
        return Task.FromResult(true);
    }

    public Task SetTrustedAsync(DeviceId deviceId, bool trusted, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        LastTrustedValue = trusted;
        return Task.CompletedTask;
    }

    public bool? LastTrustedValue { get; private set; }

    public Task SoftReconnectAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task DisconnectLinkAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        cancellationToken.ThrowIfCancellationRequested();
        LastDisconnected = deviceId;
        return Task.CompletedTask;
    }

    public DeviceId? LastDisconnected { get; private set; }
}
