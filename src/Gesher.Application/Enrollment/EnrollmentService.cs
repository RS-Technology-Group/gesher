using Gesher.Application.Ports;
using Gesher.Core.Devices;
using Gesher.Core.Enrollment;

namespace Gesher.Application.Enrollment;

public sealed class EnrollmentService
{
    private readonly EnrollmentMachine _machine;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly IAdapterNaming _adapterNaming;
    private readonly IEnrollmentWindow _enrollmentWindow;
    private readonly ISessionMaterialFactory _sessionMaterialFactory;
    private readonly IPhoneRegistrationStore _registrationStore;
    private readonly IEnrollmentRecoveryStore _recoveryStore;
    private readonly IBondManager _bondManager;
    private readonly IAncsSolicitAdvertiser _ancsSolicit;
    private readonly IPairingProfileWake _profileWake;
    private readonly IClock _clock;
    private readonly TimeSpan _windowDuration;
    private DateTimeOffset? _windowExpiresAt;

    public EnrollmentService(
        EnrollmentMachine machine,
        ExclusivePhoneRegistry registry,
        IAdapterNaming adapterNaming,
        IEnrollmentWindow enrollmentWindow,
        ISessionMaterialFactory sessionMaterialFactory,
        IPhoneRegistrationStore registrationStore,
        IEnrollmentRecoveryStore recoveryStore,
        IBondManager bondManager,
        IClock clock,
        TimeSpan? windowDuration = null,
        IAncsSolicitAdvertiser? ancsSolicit = null,
        IPairingProfileWake? profileWake = null)
    {
        _machine = machine ?? throw new ArgumentNullException(nameof(machine));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _adapterNaming = adapterNaming ?? throw new ArgumentNullException(nameof(adapterNaming));
        _enrollmentWindow = enrollmentWindow ?? throw new ArgumentNullException(nameof(enrollmentWindow));
        _sessionMaterialFactory = sessionMaterialFactory ?? throw new ArgumentNullException(nameof(sessionMaterialFactory));
        _registrationStore = registrationStore ?? throw new ArgumentNullException(nameof(registrationStore));
        _recoveryStore = recoveryStore ?? throw new ArgumentNullException(nameof(recoveryStore));
        _bondManager = bondManager ?? throw new ArgumentNullException(nameof(bondManager));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _windowDuration = windowDuration ?? TimeSpan.FromSeconds(120);
        _ancsSolicit = ancsSolicit ?? NullAncsSolicitAdvertiser.Instance;
        _profileWake = profileWake ?? NullPairingProfileWake.Instance;
    }

    public EnrollmentState State => _machine.State;

    public SessionCode? SessionCode => _machine.SessionCode;

    public TemporaryAdapterName? TemporaryName => _machine.TemporaryName;

    public string? PendingDisplayName => _machine.PendingDisplayName;

    public PhoneRegistration? Registration => _registry.Current;

    public event Action? Changed;

    public int? WindowSecondsRemaining
    {
        get
        {
            if (_machine.State != EnrollmentState.WindowOpen || _windowExpiresAt is null)
            {
                return null;
            }

            int seconds = (int)Math.Ceiling((_windowExpiresAt.Value - _clock.UtcNow).TotalSeconds);
            return Math.Max(0, seconds);
        }
    }

    public async Task RecoverAfterCrashAsync(CancellationToken cancellationToken)
    {
        EnrollmentRecovery? recovery = await _recoveryStore.LoadAsync(cancellationToken);
        string currentAlias = await _adapterNaming.GetAliasAsync(cancellationToken);
        if (recovery is null && !TemporaryAdapterName.IsTemporaryAlias(currentAlias))
        {
            return;
        }

        string originalAlias = recovery?.OriginalAlias ?? Environment.MachineName;
        await _enrollmentWindow.CloseAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(originalAlias) &&
            !string.Equals(currentAlias, originalAlias, StringComparison.Ordinal))
        {
            await _adapterNaming.SetAliasAsync(originalAlias, cancellationToken);
        }

        await _recoveryStore.ClearAsync(cancellationToken);
    }

    public async Task<bool> RequestConnectAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_machine.Apply(EnrollmentEvent.RequestConnect))
        {
            return false;
        }

        NotifyChanged();
        return true;
    }

    public async Task<bool> AcceptConsentAndOpenWindowAsync(CancellationToken cancellationToken)
    {
        if (!_machine.Apply(EnrollmentEvent.AcceptConsent))
        {
            return false;
        }

        string originalAlias = await _adapterNaming.GetAliasAsync(cancellationToken);
        SessionCode sessionCode = _sessionMaterialFactory.CreateSessionCode();
        TemporaryAdapterName temporaryName = _sessionMaterialFactory.CreateTemporaryAdapterName();

        if (!_machine.BeginWindow(originalAlias, sessionCode, temporaryName))
        {
            return false;
        }

        await _recoveryStore.SaveAsync(originalAlias, temporaryName.Value, cancellationToken);
        await _adapterNaming.SetAliasAsync(temporaryName.Value, cancellationToken);
        await _enrollmentWindow.OpenAsync(cancellationToken);
        await _ancsSolicit.StartAsync(TimeSpan.FromSeconds(300), cancellationToken);
        _windowExpiresAt = _clock.UtcNow.Add(_windowDuration);
        NotifyChanged();
        return true;
    }

    public async Task<bool> CancelAsync(CancellationToken cancellationToken)
    {
        string? originalAlias = _machine.OriginalAdapterName;
        if (!_machine.Apply(EnrollmentEvent.Cancel))
        {
            return false;
        }

        await _ancsSolicit.StopAsync(cancellationToken);
        await RestoreAdapterAsync(originalAlias, cancellationToken);
        _windowExpiresAt = null;
        NotifyChanged();
        return true;
    }

    public async Task<bool> ExpireIfDueAsync(CancellationToken cancellationToken)
    {
        if (_machine.State != EnrollmentState.WindowOpen || _windowExpiresAt is null)
        {
            return false;
        }

        if (_clock.UtcNow < _windowExpiresAt.Value)
        {
            return false;
        }

        string? originalAlias = _machine.OriginalAdapterName;
        if (!_machine.Apply(EnrollmentEvent.Expire))
        {
            return false;
        }

        await _ancsSolicit.StopAsync(cancellationToken);
        await RestoreAdapterAsync(originalAlias, cancellationToken);
        _windowExpiresAt = null;
        NotifyChanged();
        return true;
    }

    public async Task<bool> CompletePairingAsync(DeviceId deviceId, string displayName, CancellationToken cancellationToken)
    {
        if (!_machine.CompletePairing(deviceId, displayName))
        {
            return false;
        }

        _windowExpiresAt = null;
        NotifyChanged();
        await _ancsSolicit.StartAsync(TimeSpan.FromSeconds(300), cancellationToken);
        await _enrollmentWindow.CloseAsync(cancellationToken);
        _ = PostPairBackgroundAsync(deviceId);
        NotifyChanged();
        return true;
    }

    private async Task PostPairBackgroundAsync(DeviceId deviceId)
    {
        try
        {
            await _bondManager.SetTrustedAsync(deviceId, true, CancellationToken.None);
        }
        catch
        {
        }

        try
        {
            await _profileWake.WakeAsync(deviceId, CancellationToken.None);
        }
        catch
        {
        }

        try
        {
            await _bondManager.SoftReconnectAsync(deviceId, CancellationToken.None);
        }
        catch
        {
        }

        try
        {
            await _bondManager.SetTrustedAsync(deviceId, true, CancellationToken.None);
            await _profileWake.WakeAsync(deviceId, CancellationToken.None);
        }
        catch
        {
        }

        _ = AwaitLeBondBackgroundAsync(deviceId);
    }

    private async Task AwaitLeBondBackgroundAsync(DeviceId deviceId)
    {
        try
        {
            _ = await _bondManager.TryAwaitLeBondAsync(deviceId, TimeSpan.FromSeconds(45), CancellationToken.None);
        }
        catch
        {
        }
    }

    public async Task<bool> ConfirmDeviceAsync(CancellationToken cancellationToken)
    {
        string? originalAlias = _machine.OriginalAdapterName;
        if (!_machine.Apply(EnrollmentEvent.ConfirmDevice))
        {
            return false;
        }

        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return false;
        }

        await _registrationStore.SaveAsync(registration, cancellationToken);
        await _ancsSolicit.StartAsync(TimeSpan.FromSeconds(240), cancellationToken);
        await RestoreAdapterAliasAsync(originalAlias, cancellationToken);
        NotifyChanged();
        return true;
    }

    public async Task<bool> RejectDeviceAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? originalAlias = _machine.OriginalAdapterName;
        if (!_machine.Apply(EnrollmentEvent.RejectDevice))
        {
            return false;
        }

        await _ancsSolicit.StopAsync(cancellationToken);
        await RestoreAdapterAliasAsync(originalAlias, cancellationToken);
        NotifyChanged();
        return true;
    }

    public async Task<bool> ForgetPhoneAsync(CancellationToken cancellationToken)
    {
        PhoneRegistration? registration = _registry.Current;
        if (!_machine.Apply(EnrollmentEvent.ForgetPhone))
        {
            return false;
        }

        await _registrationStore.ClearAsync(cancellationToken);
        if (registration is not null)
        {
            await _bondManager.RemoveBondAsync(registration.DeviceId, cancellationToken);
        }

        NotifyChanged();
        return true;
    }

    public async Task LoadRegistrationAsync(CancellationToken cancellationToken)
    {
        PhoneRegistration? registration = await _registrationStore.LoadAsync(cancellationToken);
        if (registration is null)
        {
            return;
        }

        _registry.Restore(registration);
        _machine.AdoptExistingRegistration();
    }

    private async Task RestoreAdapterAsync(string? originalAlias, CancellationToken cancellationToken)
    {
        await _enrollmentWindow.CloseAsync(cancellationToken);
        await RestoreAdapterAliasAsync(originalAlias, cancellationToken);
    }

    private async Task RestoreAdapterAliasAsync(string? originalAlias, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(originalAlias))
        {
            await _adapterNaming.SetAliasAsync(originalAlias, cancellationToken);
        }

        await _recoveryStore.ClearAsync(cancellationToken);
    }

    private void NotifyChanged() => Changed?.Invoke();
}
