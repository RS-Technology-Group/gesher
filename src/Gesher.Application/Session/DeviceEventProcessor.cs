using Gesher.Application.Enrollment;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;

namespace Gesher.Application.Session;

public sealed class DeviceEventProcessor
{
    private readonly ExclusivePhoneRegistry _registry;
    private readonly EnrollmentService _enrollment;
    private readonly SessionController _session;

    public DeviceEventProcessor(
        ExclusivePhoneRegistry registry,
        EnrollmentService enrollment,
        SessionController session)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _enrollment = enrollment ?? throw new ArgumentNullException(nameof(enrollment));
        _session = session ?? throw new ArgumentNullException(nameof(session));
    }

    public async Task ProcessAsync(DeviceEvent deviceEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deviceEvent);
        DeviceId deviceId = DeviceId.FromBondKey(deviceEvent.BondKey);

        if (_enrollment.State == EnrollmentState.WindowOpen &&
            deviceEvent.Kind == DeviceEventKind.Paired)
        {
            string displayName = string.IsNullOrWhiteSpace(deviceEvent.DisplayName)
                ? "Phone"
                : deviceEvent.DisplayName;
            await _enrollment.CompletePairingAsync(deviceId, displayName, cancellationToken);
            return;
        }

        if (!_registry.Accepts(deviceId))
        {
            return;
        }

        switch (deviceEvent.Kind)
        {
            case DeviceEventKind.Connected:
            case DeviceEventKind.ServicesResolved:
                await _session.HandleRegisteredLinkUpAsync(cancellationToken);
                break;
            case DeviceEventKind.Disconnected:
                await _session.HandleRegisteredLinkDownAsync(cancellationToken);
                break;
            case DeviceEventKind.Unpaired:
                await _session.ForgetPhoneAsync(cancellationToken);
                break;
            case DeviceEventKind.Paired:
                break;
            default:
                break;
        }
    }
}
