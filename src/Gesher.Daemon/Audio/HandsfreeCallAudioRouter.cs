using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Bluetooth.Audio;
using Gesher.Core.Devices;
using Microsoft.Extensions.Logging;

namespace Gesher.Daemon.Audio;

public sealed class HandsfreeCallAudioRouter : ICallAudioRouter
{
    private readonly BluezCallAudioClient _bluez;
    private readonly PipeWireTelephonyClient _telephony;
    private readonly PhoneSessionState _session;
    private readonly ILogger<HandsfreeCallAudioRouter> _logger;

    public HandsfreeCallAudioRouter(
        BluezCallAudioClient bluez,
        PipeWireTelephonyClient telephony,
        PhoneSessionState session,
        ILogger<HandsfreeCallAudioRouter> logger)
    {
        _bluez = bluez ?? throw new ArgumentNullException(nameof(bluez));
        _telephony = telephony ?? throw new ArgumentNullException(nameof(telephony));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task EnsureLinkAsync(CancellationToken cancellationToken)
    {
        if (_session.UserSuspended)
        {
            return;
        }

        string? bondKey = await _bluez.TryGetRegisteredBondKeyAsync(cancellationToken);
        if (bondKey is null)
        {
            return;
        }

        await _bluez.EngageForCallAsync(cancellationToken);
        for (int i = 0; i < 15; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await _telephony.EnsureGatewayAsync(bondKey, cancellationToken))
            {
                _logger.LogInformation("HFP gateway ready for {Bond}", bondKey);
                return;
            }

            await Task.Delay(300, cancellationToken);
            await _bluez.EngageForCallAsync(cancellationToken);
        }

        _logger.LogWarning("HFP gateway not available after ConnectProfile");
    }

    public async Task EngageForCallAsync(CancellationToken cancellationToken)
    {
        if (_session.UserSuspended)
        {
            return;
        }

        await EnsureLinkAsync(cancellationToken);
        string? bondKey = await _bluez.TryGetRegisteredBondKeyAsync(cancellationToken);
        if (bondKey is null)
        {
            return;
        }

        bool activated = await _telephony.ActivateTransportAsync(bondKey, cancellationToken);
        _logger.LogInformation("HFP transport Activate={Activated}", activated);
    }

    public Task ReleaseFromCallAsync(CancellationToken cancellationToken) =>
        _bluez.ReleaseFromCallAsync(cancellationToken);

    public async Task<bool> AnswerIncomingAsync(CancellationToken cancellationToken)
    {
        await EnsureLinkAsync(cancellationToken);
        string? bondKey = await _bluez.TryGetRegisteredBondKeyAsync(cancellationToken);
        if (bondKey is null)
        {
            return false;
        }

        bool answered = await _telephony.AnswerIncomingAsync(bondKey, cancellationToken);
        bool activated = await _telephony.ActivateTransportAsync(bondKey, cancellationToken);
        _logger.LogInformation("HFP Answer={Answered} Activate={Activated}", answered, activated);
        return answered || activated;
    }

    public async Task<bool> RejectIncomingAsync(CancellationToken cancellationToken)
    {
        await EnsureLinkAsync(cancellationToken);
        string? bondKey = await _bluez.TryGetRegisteredBondKeyAsync(cancellationToken);
        if (bondKey is null)
        {
            return false;
        }

        return await _telephony.RejectIncomingAsync(bondKey, cancellationToken);
    }

    public async Task<bool> DialAsync(string number, CancellationToken cancellationToken)
    {
        await EnsureLinkAsync(cancellationToken);
        string? bondKey = await _bluez.TryGetRegisteredBondKeyAsync(cancellationToken);
        if (bondKey is null)
        {
            return false;
        }

        bool dialed = await _telephony.DialAsync(bondKey, number, cancellationToken);
        _logger.LogInformation("HFP Dial={Dialed}", dialed);
        return dialed;
    }

    public async Task<bool> HasLiveCallAsync(CancellationToken cancellationToken)
    {
        string? bondKey = await _bluez.TryGetRegisteredBondKeyAsync(cancellationToken);
        if (bondKey is null)
        {
            return false;
        }

        return await _telephony.HasLiveCallAsync(bondKey, cancellationToken);
    }

    public async Task<TelephonyCallSnapshot> GetTelephonySnapshotAsync(CancellationToken cancellationToken)
    {
        string? bondKey = await _bluez.TryGetRegisteredBondKeyAsync(cancellationToken);
        if (bondKey is null)
        {
            return new TelephonyCallSnapshot(TelephonyCallKind.None, string.Empty);
        }

        return await _telephony.GetTelephonySnapshotAsync(bondKey, cancellationToken);
    }
}
