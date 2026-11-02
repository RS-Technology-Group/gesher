using Gesher.Core.Devices;

namespace Gesher.Core.Enrollment;

public sealed class EnrollmentMachine
{
    private readonly ExclusivePhoneRegistry _registry;
    private EnrollmentState _state = EnrollmentState.Idle;
    private SessionCode? _sessionCode;
    private TemporaryAdapterName? _temporaryName;
    private string? _originalAdapterName;
    private string? _pendingDisplayName;
    private DeviceId? _pendingDeviceId;

    public EnrollmentMachine(ExclusivePhoneRegistry registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        if (registry.HasRegistration)
        {
            _state = EnrollmentState.Registered;
        }
    }

    public EnrollmentState State => _state;

    public SessionCode? SessionCode => _sessionCode;

    public TemporaryAdapterName? TemporaryName => _temporaryName;

    public string? OriginalAdapterName => _originalAdapterName;

    public string? PendingDisplayName => _pendingDisplayName;

    public void AdoptExistingRegistration()
    {
        if (_registry.HasRegistration)
        {
            _state = EnrollmentState.Registered;
        }
    }

    public bool Apply(EnrollmentEvent enrollmentEvent) => enrollmentEvent switch
    {
        EnrollmentEvent.RequestConnect => OnRequestConnect(),
        EnrollmentEvent.AcceptConsent => OnAcceptConsent(),
        EnrollmentEvent.Cancel => OnCancel(),
        EnrollmentEvent.Expire => OnExpire(),
        EnrollmentEvent.PairingCompleted => false,
        EnrollmentEvent.ConfirmDevice => OnConfirmDevice(),
        EnrollmentEvent.RejectDevice => OnRejectDevice(),
        EnrollmentEvent.ForgetPhone => OnForgetPhone(),
        _ => false
    };

    public bool BeginWindow(string originalAdapterName, SessionCode sessionCode, TemporaryAdapterName temporaryName)
    {
        if (_state != EnrollmentState.ConsentRequired)
        {
            return false;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(originalAdapterName);
        ArgumentNullException.ThrowIfNull(sessionCode);
        ArgumentNullException.ThrowIfNull(temporaryName);

        _originalAdapterName = originalAdapterName;
        _sessionCode = sessionCode;
        _temporaryName = temporaryName;
        _state = EnrollmentState.WindowOpen;
        return true;
    }

    public bool CompletePairing(DeviceId deviceId, string displayName)
    {
        if (_state != EnrollmentState.WindowOpen)
        {
            return false;
        }

        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        _pendingDeviceId = deviceId;
        _pendingDisplayName = displayName;
        ClearWindowSecrets();
        _state = EnrollmentState.AwaitingConfirmation;
        return true;
    }

    private bool OnRequestConnect()
    {
        if (_state != EnrollmentState.Idle || _registry.HasRegistration)
        {
            return false;
        }

        _state = EnrollmentState.ConsentRequired;
        return true;
    }

    private bool OnAcceptConsent()
    {
        if (_state != EnrollmentState.ConsentRequired)
        {
            return false;
        }

        return true;
    }

    private bool OnCancel()
    {
        if (_state is EnrollmentState.ConsentRequired or EnrollmentState.WindowOpen or EnrollmentState.AwaitingConfirmation)
        {
            ClearWindowSecrets();
            ClearPending();
            _state = EnrollmentState.Idle;
            return true;
        }

        return false;
    }

    private bool OnExpire()
    {
        if (_state != EnrollmentState.WindowOpen)
        {
            return false;
        }

        ClearWindowSecrets();
        _state = EnrollmentState.Idle;
        return true;
    }

    private bool OnConfirmDevice()
    {
        if (_state != EnrollmentState.AwaitingConfirmation || _pendingDeviceId is null || _pendingDisplayName is null)
        {
            return false;
        }

        if (!_registry.TryRegister(_pendingDeviceId, _pendingDisplayName))
        {
            return false;
        }

        ClearPending();
        _state = EnrollmentState.Registered;
        return true;
    }

    private bool OnRejectDevice()
    {
        if (_state != EnrollmentState.AwaitingConfirmation)
        {
            return false;
        }

        ClearPending();
        _state = EnrollmentState.Idle;
        return true;
    }

    private bool OnForgetPhone()
    {
        if (_state != EnrollmentState.Registered && !_registry.HasRegistration)
        {
            return false;
        }

        _registry.Forget();
        ClearWindowSecrets();
        ClearPending();
        _state = EnrollmentState.Idle;
        return true;
    }

    private void ClearWindowSecrets()
    {
        _sessionCode = null;
        _temporaryName = null;
    }

    private void ClearPending()
    {
        _pendingDeviceId = null;
        _pendingDisplayName = null;
    }
}
