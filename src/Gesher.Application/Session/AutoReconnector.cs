using Gesher.Application.Ports;
using Gesher.Core.Devices;

namespace Gesher.Application.Session;

/// <summary>Retries the registered phone with growing intervals while the user allows it.</summary>
public sealed class AutoReconnector
{
    public static readonly IReadOnlyList<TimeSpan> Delays =
    [
        TimeSpan.FromSeconds(15),
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(10)
    ];

    private readonly ExclusivePhoneRegistry _registry;
    private readonly PhoneSessionState _session;
    private readonly IBondManager _bonds;
    private readonly IReconnectPreferenceStore _store;
    private readonly IClock _clock;
    private readonly object _gate = new();
    private bool _enabled = true;
    private bool _paused;
    private int _attempts;
    private DateTimeOffset? _dueAt;
    private CancellationTokenSource? _attemptCts;
    private Task _attempt = Task.CompletedTask;

    public AutoReconnector(
        ExclusivePhoneRegistry registry,
        PhoneSessionState session,
        IBondManager bonds,
        IReconnectPreferenceStore store,
        IClock clock)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _bonds = bonds ?? throw new ArgumentNullException(nameof(bonds));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public bool Enabled
    {
        get
        {
            lock (_gate)
            {
                return _enabled;
            }
        }
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        bool enabled = await _store.LoadEnabledAsync(cancellationToken);
        lock (_gate)
        {
            _enabled = enabled;
        }
    }

    public async Task SetEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        await _store.SaveEnabledAsync(enabled, cancellationToken);
        lock (_gate)
        {
            _enabled = enabled;
        }

        await CancelAsync();
    }

    /// <summary>Stops attempts after the user quits the app, until it opens again. Not persisted.</summary>
    public Task SetPausedAsync(bool paused)
    {
        lock (_gate)
        {
            _paused = paused;
        }

        return CancelAsync();
    }

    /// <summary>Stops the current attempt and restarts the intervals.</summary>
    public Task CancelAsync()
    {
        lock (_gate)
        {
            ResetUnlocked();
            return _attempt;
        }
    }

    /// <summary>Starts an attempt when one is due. Never waits for it.</summary>
    public void Tick()
    {
        lock (_gate)
        {
            if (!_enabled || _paused || _session.UserSuspended || _session.PhoneConnected ||
                _registry.Current is not { } phone)
            {
                ResetUnlocked();
                return;
            }

            if (!_attempt.IsCompleted)
            {
                return;
            }

            DateTimeOffset now = _clock.UtcNow;
            _dueAt ??= now + Delays[Math.Min(_attempts, Delays.Count - 1)];
            if (now < _dueAt)
            {
                return;
            }

            _attempts++;
            _dueAt = null;
            _attemptCts?.Dispose();
            _attemptCts = new CancellationTokenSource();
            _attempt = TryConnectAsync(phone.DeviceId, _attemptCts.Token);
        }
    }

    private async Task TryConnectAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        // Leave the lock before any Bluetooth call.
        await Task.Yield();
        try
        {
            await _bonds.ConnectLinkAsync(deviceId, cancellationToken);
        }
        catch (Exception)
        {
            // The next interval retries. The watcher reports a successful link.
        }
    }

    private void ResetUnlocked()
    {
        _attempts = 0;
        _dueAt = null;
        _attemptCts?.Cancel();
    }
}
