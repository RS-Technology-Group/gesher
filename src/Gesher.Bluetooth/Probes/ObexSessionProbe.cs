using Gesher.Application.Ports;
using Gesher.Bluetooth.Obex;
using Gesher.Core.Authorization;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Probes;

public sealed class ObexSessionProbe : IResourceProbe
{
    private const int MaxAttempts = 2;
    private static readonly TimeSpan AttemptDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan CreateTimeout = TimeSpan.FromSeconds(8);

    private readonly BluezSystemConnection _system;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly IDeviceInventory _inventory;
    private readonly string _target;

    public ObexSessionProbe(
        BluezSystemConnection system,
        ExclusivePhoneRegistry registry,
        IDeviceInventory inventory,
        ResourceKind kind,
        string target)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        Kind = kind;
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        _target = target;
    }

    public ResourceKind Kind { get; }

    public async Task<AuthorizationStatus> ProbeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return AuthorizationStatus.NeedsAuthorization;
        }

        DiscoveredDevice? device = await _inventory.FindByDeviceIdAsync(registration.DeviceId, cancellationToken);
        if (device is null || !device.Connected)
        {
            return AuthorizationStatus.Unavailable;
        }

        string? address = await ObexClient.ResolveRegisteredAddressAsync(_system.Connection, registration.DeviceId);
        if (address is null)
        {
            return AuthorizationStatus.Unavailable;
        }

        AuthorizationStatus lastTransport = AuthorizationStatus.Unavailable;
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (attempt > 0)
            {
                await Task.Delay(AttemptDelay, cancellationToken);
            }

            AuthorizationStatus result = await ProbeOnceAsync(address, cancellationToken);
            if (result is AuthorizationStatus.Authorized or AuthorizationStatus.NeedsAuthorization)
            {
                return result;
            }

            lastTransport = result;
        }

        return lastTransport;
    }

    private async Task<AuthorizationStatus> ProbeOnceAsync(string address, CancellationToken cancellationToken)
    {
        await using SessionBusConnection session = new();
        await session.ConnectAsync();
        try
        {
            Task<ObjectPath> createTask = ObexClient.CreateSessionAsync(session.Connection, address, _target);
            Task finished = await Task.WhenAny(createTask, Task.Delay(CreateTimeout, cancellationToken));
            if (finished != createTask)
            {
                return AuthorizationStatus.Unavailable;
            }

            ObjectPath sessionPath = await createTask;
            try
            {
                if (Kind == ResourceKind.Contacts)
                {
                    await ObexClient.SelectPhonebookAsync(session.Connection, sessionPath);
                    ushort size = await ObexClient.GetPhonebookSizeAsync(session.Connection, sessionPath);
                    return size > 0
                        ? AuthorizationStatus.Authorized
                        : AuthorizationStatus.NeedsAuthorization;
                }

                for (int wait = 0; wait < 20; wait++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (await ObexClient.IsMessageAccessAliveAsync(session.Connection, sessionPath))
                    {
                        return AuthorizationStatus.Authorized;
                    }

                    await Task.Delay(100, cancellationToken);
                }

                return AuthorizationStatus.NeedsAuthorization;
            }
            finally
            {
                try
                {
                    await ObexClient.RemoveSessionAsync(session.Connection, sessionPath);
                }
                catch (DBusExceptionBase)
                {
                }
            }
        }
        catch (DBusExceptionBase)
        {
            return AuthorizationStatus.NeedsAuthorization;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return AuthorizationStatus.Unavailable;
        }
    }
}
