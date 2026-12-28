using Gesher.Application.Ports;
using Gesher.Bluetooth;
using Gesher.Core.Devices;
using Microsoft.Extensions.Logging;

namespace Gesher.Daemon.Pairing;

public sealed class PostPairWarmup : IPostPairWarmup
{
    private readonly IMessageClient _messages;
    private readonly ICallAudioRouter _callAudio;
    private readonly IAncsClient _ancs;
    private readonly IAncsSolicitAdvertiser _ancsSolicit;
    private readonly IPairingProfileWake _profileWake;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly IBondManager _bonds;
    private readonly BluezMapClientProfile _mapClientProfile;
    private readonly ILogger<PostPairWarmup> _logger;

    public PostPairWarmup(
        IMessageClient messages,
        ICallAudioRouter callAudio,
        IAncsClient ancs,
        IAncsSolicitAdvertiser ancsSolicit,
        IPairingProfileWake profileWake,
        ExclusivePhoneRegistry registry,
        IBondManager bonds,
        BluezMapClientProfile mapClientProfile,
        ILogger<PostPairWarmup> logger)
    {
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _callAudio = callAudio ?? throw new ArgumentNullException(nameof(callAudio));
        _ancs = ancs ?? throw new ArgumentNullException(nameof(ancs));
        _ancsSolicit = ancsSolicit ?? throw new ArgumentNullException(nameof(ancsSolicit));
        _profileWake = profileWake ?? throw new ArgumentNullException(nameof(profileWake));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _bonds = bonds ?? throw new ArgumentNullException(nameof(bonds));
        _mapClientProfile = mapClientProfile ?? throw new ArgumentNullException(nameof(mapClientProfile));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return;
        }

        DeviceId deviceId = registration.DeviceId;
        _logger.LogInformation("Post-pair warmup starting");
        await _mapClientProfile.EnsureRegisteredAsync(cancellationToken);
        await _bonds.SetTrustedAsync(deviceId, true, cancellationToken);
        await _ancsSolicit.StartAsync(TimeSpan.FromSeconds(240), cancellationToken);

        try
        {
            await _profileWake.WakeAsync(deviceId, cancellationToken);
            _logger.LogInformation("Post-pair MAP wake #1 (Show Message prompt)");
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Post-pair MAP wake #1 failed ({ErrorType})", ex.GetType().Name);
        }

        try
        {
            await _bonds.SoftReconnectAsync(deviceId, cancellationToken);
            _logger.LogInformation("Post-pair soft reconnect done");
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Post-pair soft reconnect failed ({ErrorType})", ex.GetType().Name);
        }

        await Task.Delay(TimeSpan.FromSeconds(4), cancellationToken);
        await _bonds.SetTrustedAsync(deviceId, true, cancellationToken);

        try
        {
            await _profileWake.WakeAsync(deviceId, cancellationToken);
            _logger.LogInformation("Post-pair MAP wake #2 (Show Message prompt)");
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Post-pair MAP wake #2 failed ({ErrorType})", ex.GetType().Name);
        }

        _ = FinishLeAndAncsAsync(deviceId, cancellationToken);
        _ = DelayedMapWakeAsync(deviceId);
        _logger.LogInformation("Post-pair warmup finished (MAP path done; LE/ANCS in background)");
    }

    private async Task FinishLeAndAncsAsync(DeviceId deviceId, CancellationToken cancellationToken)
    {
        try
        {
            _ = await _bonds.TryAwaitLeBondAsync(deviceId, TimeSpan.FromSeconds(30), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Post-pair LE bond wait failed ({ErrorType})", ex.GetType().Name);
        }

        try
        {
            await _ancs.StartAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Post-pair ANCS start deferred ({ErrorType})", ex.GetType().Name);
        }

        try
        {
            _ = await _messages.SendSmsAsync("000", "Gesher post-pair MAP probe", cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Post-pair MAP/SMS probe failed ({ErrorType})", ex.GetType().Name);
        }

        try
        {
            await _callAudio.EnsureLinkAsync(cancellationToken);
            _logger.LogInformation("Post-pair HFP link ensured");
        }
        catch (Exception ex)
        {
            _logger.LogInformation("Post-pair HFP ensure failed ({ErrorType})", ex.GetType().Name);
        }
    }

    private async Task DelayedMapWakeAsync(DeviceId deviceId)
    {
        foreach (int delaySeconds in new[] { 10, 30 })
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
                await _bonds.SetTrustedAsync(deviceId, true, CancellationToken.None);
                await _profileWake.WakeAsync(deviceId, CancellationToken.None);
                _logger.LogInformation("Post-pair delayed MAP wake after {Seconds}s", delaySeconds);
            }
            catch (Exception ex)
            {
                _logger.LogInformation("Post-pair delayed MAP wake failed after {Seconds}s ({ErrorType})", delaySeconds, ex.GetType().Name);
            }
        }
    }
}
