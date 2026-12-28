using System.Diagnostics;
using System.Text.RegularExpressions;
using Gesher.Application.Calls;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Bluetooth.Audio;
using Gesher.Core.Calls;
using Gesher.Core.Devices;
using Microsoft.Extensions.Logging;

namespace Gesher.Daemon.Audio;

public sealed class CallAudioHost
{
    private readonly CallEventService _calls;
    private readonly ICallAudioRouter _router;
    private readonly BluezCallAudioClient _bluez;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly PhoneSessionState _session;
    private readonly ILogger<CallAudioHost> _logger;
    private readonly object _gate = new();
    private bool _engaged;
    private bool _telephonyLiveSeen;
    private int _telephonyGoneStreak;
    private int _sessionGoneStreak;
    private uint? _savedDefaultSink;
    private uint? _savedDefaultSource;
    private CancellationTokenSource? _pollCts;
    private CancellationTokenSource? _sessionPollCts;

    public CallAudioHost(
        CallEventService calls,
        ICallAudioRouter router,
        BluezCallAudioClient bluez,
        ExclusivePhoneRegistry registry,
        PhoneSessionState session,
        ILogger<CallAudioHost> logger)
    {
        _calls = calls ?? throw new ArgumentNullException(nameof(calls));
        _router = router ?? throw new ArgumentNullException(nameof(router));
        _bluez = bluez ?? throw new ArgumentNullException(nameof(bluez));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _calls.CallChanged += OnCallChanged;
        StartSessionPoll();
        if (_session.UserSuspended)
        {
            _logger.LogInformation("Skipping initial HFP link (user disconnected)");
            return;
        }

        try
        {
            await _router.EnsureLinkAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Initial HFP link failed ({ErrorType})", ex.GetType().Name);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _calls.CallChanged -= OnCallChanged;
        StopSessionPoll();
        StopPoll();
        if (_engaged)
        {
            await ReleaseAsync(cancellationToken);
        }
    }

    private void StartSessionPoll()
    {
        StopSessionPoll();
        CancellationTokenSource cts = new();
        _sessionPollCts = cts;
        _ = SessionPollAsync(cts.Token);
    }

    private void StopSessionPoll()
    {
        CancellationTokenSource? cts = Interlocked.Exchange(ref _sessionPollCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }

    private async Task SessionPollAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (_registry.Current is null || _session.UserSuspended)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                    continue;
                }

                TelephonyCallSnapshot snapshot =
                    await _router.GetTelephonySnapshotAsync(cancellationToken);
                PhoneCall current = _calls.Current;
                if (snapshot.Kind == TelephonyCallKind.Incoming)
                {
                    if (current.Phase is CallPhase.Idle or CallPhase.Missed or CallPhase.Ended ||
                        (current.Phase == CallPhase.Ringing && current.AncsUid is null))
                    {
                        _calls.NotifyIncoming(snapshot.RemoteLabel);
                    }
                }
                else if (snapshot.Kind == TelephonyCallKind.Active)
                {
                    if (current.Phase == CallPhase.Ringing && current.AncsUid is null)
                    {
                        _calls.NotifyOutbound(snapshot.RemoteLabel);
                    }
                }
                else if (current.AncsUid is null &&
                         current.Phase is CallPhase.Ringing or CallPhase.Active)
                {
                    _sessionGoneStreak++;
                    if (_sessionGoneStreak >= 2)
                    {
                        _sessionGoneStreak = 0;
                        _calls.NotifyHangup();
                    }
                }
                else
                {
                    _sessionGoneStreak = 0;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogDebug("HFP session poll failed ({ErrorType})", ex.GetType().Name);
            }

            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(750), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private void OnCallChanged(PhoneCall call)
    {
        _ = HandleCallChangedAsync(call);
    }

    private async Task HandleCallChangedAsync(PhoneCall call)
    {
        try
        {
            if (_session.UserSuspended)
            {
                return;
            }

            if (call.Phase is CallPhase.Ringing or CallPhase.Active)
            {
                await EngageAsync(CancellationToken.None);
                if (call.Phase == CallPhase.Active)
                {
                    await _router.EngageForCallAsync(CancellationToken.None);
                }

                return;
            }

            if (call.Phase is CallPhase.Ended or CallPhase.Missed or CallPhase.Idle)
            {
                await ReleaseAsync(CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Call audio route failed ({ErrorType})", ex.GetType().Name);
        }
    }

    private async Task EngageAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_engaged)
            {
                return;
            }

            _engaged = true;
            _telephonyLiveSeen = false;
            _telephonyGoneStreak = 0;
        }

        _logger.LogInformation("Engaging call audio route");
        CaptureDefaults();
        await _router.EngageForCallAsync(cancellationToken);
        await TrySetPipeWireCallProfileAsync();
        StartPoll();
    }

    private async Task ReleaseAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_engaged)
            {
                return;
            }

            _engaged = false;
            _telephonyLiveSeen = false;
            _telephonyGoneStreak = 0;
        }

        StopPoll();
        _logger.LogInformation("Releasing call audio route");
        await TrySetPipeWireProfileAsync("off", 0);
        RestoreDefaults();
        await _router.ReleaseFromCallAsync(cancellationToken);
    }

    private void StartPoll()
    {
        StopPoll();
        CancellationTokenSource cts = new();
        _pollCts = cts;
        _ = PollAsync(cts.Token);
    }

    private void StopPoll()
    {
        CancellationTokenSource? cts = Interlocked.Exchange(ref _pollCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                IReadOnlyList<CallAudioTransportSnapshot> transports =
                    await _bluez.ListCallTransportsAsync(cancellationToken);
                bool hasCallTransport = false;
                foreach (CallAudioTransportSnapshot transport in transports)
                {
                    if (transport.IsCallProfile)
                    {
                        hasCallTransport = true;
                        _logger.LogInformation(
                            "Call MediaTransport state={State} uuid={Uuid}",
                            transport.State,
                            transport.Uuid);
                    }
                }

                if (hasCallTransport)
                {
                    await TrySetPipeWireCallProfileAsync();
                    await TryPreferBluezNodesAsync();
                }

                PhoneCall current = _calls.Current;
                if (current.AncsUid is null &&
                    current.Phase is CallPhase.Active or CallPhase.Ringing)
                {
                    bool live = await _router.HasLiveCallAsync(cancellationToken);
                    if (live)
                    {
                        _telephonyLiveSeen = true;
                        _telephonyGoneStreak = 0;
                    }
                    else if (_telephonyLiveSeen)
                    {
                        _telephonyGoneStreak++;
                        if (_telephonyGoneStreak >= 2)
                        {
                            _telephonyLiveSeen = false;
                            _telephonyGoneStreak = 0;
                            _calls.NotifyHangup();
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Call audio poll failed ({ErrorType})", ex.GetType().Name);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task TrySetPipeWireCallProfileAsync()
    {
        uint? deviceId = await FindRegisteredBluezDeviceIdAsync();
        if (deviceId is null)
        {
            return;
        }

        await TrySetPipeWireProfileAsync("audio-gateway", 65536, deviceId.Value);
    }

    private async Task TrySetPipeWireProfileAsync(string name, uint index, uint? deviceId = null)
    {
        uint? id = deviceId ?? await FindRegisteredBluezDeviceIdAsync();
        if (id is null)
        {
            return;
        }

        string pod = $"{{ index: {index}, name: \"{name}\" }}";
        _ = await RunAsync("pw-cli", $"set-param {id.Value} Profile '{pod}'");
    }

    private async Task TryPreferBluezNodesAsync()
    {
        string status = await RunAsync("wpctl", "status");
        if (status.Length == 0)
        {
            return;
        }

        uint? sink = FindBluezNodeId(status, "Sinks:");
        uint? source = FindBluezNodeId(status, "Sources:");
        if (sink is not null)
        {
            _ = await RunAsync("wpctl", $"set-default {sink.Value}");
        }

        if (source is not null)
        {
            _ = await RunAsync("wpctl", $"set-default {source.Value}");
        }
    }

    private void CaptureDefaults()
    {
        string status = RunAsync("wpctl", "status").GetAwaiter().GetResult();
        _savedDefaultSink = FindDefaultNodeId(status, "Sinks:");
        _savedDefaultSource = FindDefaultNodeId(status, "Sources:");
    }

    private void RestoreDefaults()
    {
        if (_savedDefaultSink is uint sink)
        {
            _ = RunAsync("wpctl", $"set-default {sink}").GetAwaiter().GetResult();
        }

        if (_savedDefaultSource is uint source)
        {
            _ = RunAsync("wpctl", $"set-default {source}").GetAwaiter().GetResult();
        }

        _savedDefaultSink = null;
        _savedDefaultSource = null;
    }

    private async Task<uint?> FindRegisteredBluezDeviceIdAsync()
    {
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return null;
        }

        string inspect = await RunAsync("wpctl", "status");
        if (inspect.Length == 0)
        {
            return null;
        }

        foreach (Match match in Regex.Matches(inspect, @"^\s+(\d+)\.\s+.+$", RegexOptions.Multiline))
        {
            if (!uint.TryParse(match.Groups[1].Value, out uint id))
            {
                continue;
            }

            string detail = await RunAsync("wpctl", $"inspect {id}");
            if (detail.Contains("device.api = \"bluez5\"", StringComparison.Ordinal) &&
                detail.Contains("api.bluez5.address", StringComparison.Ordinal))
            {
                string? bond = ExtractBluezAddress(detail);
                if (bond is not null && DeviceId.FromBondKey(bond).Equals(registration.DeviceId))
                {
                    return id;
                }
            }
        }

        return null;
    }

    private static string? ExtractBluezAddress(string inspect)
    {
        Match match = Regex.Match(
            inspect,
            @"api\.bluez5\.address\s*=\s*""([0-9A-Fa-f:]+)""",
            RegexOptions.CultureInvariant);
        return match.Success ? match.Groups[1].Value.ToUpperInvariant() : null;
    }

    private static uint? FindDefaultNodeId(string status, string section)
    {
        int sectionIndex = status.IndexOf(section, StringComparison.Ordinal);
        if (sectionIndex < 0)
        {
            return null;
        }

        string slice = status[sectionIndex..];
        Match match = Regex.Match(slice, @"\*\s+(\d+)\.", RegexOptions.CultureInvariant);
        return match.Success && uint.TryParse(match.Groups[1].Value, out uint id) ? id : null;
    }

    private static uint? FindBluezNodeId(string status, string section)
    {
        int sectionIndex = status.IndexOf(section, StringComparison.Ordinal);
        if (sectionIndex < 0)
        {
            return null;
        }

        int next = status.IndexOf("├─", sectionIndex + section.Length, StringComparison.Ordinal);
        string slice = next < 0 ? status[sectionIndex..] : status[sectionIndex..next];
        foreach (Match match in Regex.Matches(slice, @"(\d+)\.\s+(.+)$", RegexOptions.Multiline))
        {
            string label = match.Groups[2].Value;
            if (label.Contains("bluez", StringComparison.OrdinalIgnoreCase) ||
                label.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase))
            {
                if (uint.TryParse(match.Groups[1].Value, out uint id))
                {
                    return id;
                }
            }
        }

        return null;
    }

    private static async Task<string> RunAsync(string fileName, string arguments)
    {
        try
        {
            using Process process = new()
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            string output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            return output;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }
}
