using System.Security.Cryptography;
using Gesher.Contracts.V1;
using Gesher.Core.Calls;

namespace Gesher.Daemon.Notifications;

internal sealed record ActivationTarget(string Kind, uint Uid, long Connection, long CallNumber, bool IsCall);

/// <summary>Links banners to their source. A code works once, briefly, and only for the same phone connection.</summary>
internal sealed class ActivationTargets
{
    internal static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(1);

    private readonly object _gate = new();
    private readonly Dictionary<uint, ActivationTarget> _banners = [];
    private readonly Dictionary<string, (ActivationTarget Target, DateTimeOffset ExpiresAt)> _codes =
        new(StringComparer.Ordinal);
    private long _connection;
    private long _callNumber;
    private bool _callLive;

    /// <summary>Phone event identifiers can repeat on the next connection, so old targets must not match.</summary>
    public void OnDisconnected()
    {
        lock (_gate)
        {
            _connection++;
        }
    }

    public void OnCallChanged(PhoneCall call)
    {
        lock (_gate)
        {
            bool live = IsLive(call);
            if (live && !_callLive)
            {
                _callNumber++;
            }

            _callLive = live;
        }
    }

    public ActivationTarget Create(string kind, uint uid = 0, bool isCall = false)
    {
        lock (_gate)
        {
            return new ActivationTarget(kind, uid, _connection, _callNumber, isCall);
        }
    }

    public void Bind(uint bannerId, ActivationTarget target)
    {
        lock (_gate)
        {
            _banners[bannerId] = target;
        }
    }

    public ActivationTarget? Find(uint bannerId)
    {
        lock (_gate)
        {
            return _banners.GetValueOrDefault(bannerId);
        }
    }

    public void Forget(uint bannerId)
    {
        lock (_gate)
        {
            _banners.Remove(bannerId);
        }
    }

    /// <summary>Locking the screen cancels clicks instead of delaying them until it unlocks.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _banners.Clear();
            _codes.Clear();
        }
    }

    public string Issue(ActivationTarget target, DateTimeOffset now)
    {
        string code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        lock (_gate)
        {
            foreach (string expired in _codes.Where(pair => pair.Value.ExpiresAt <= now).Select(pair => pair.Key).ToArray())
            {
                _codes.Remove(expired);
            }

            _codes[code] = (target, now + CodeLifetime);
        }

        return code;
    }

    /// <summary>Returns null for an unknown, used or expired code.</summary>
    public ActivationTarget? Redeem(string code, DateTimeOffset now)
    {
        lock (_gate)
        {
            return _codes.Remove(code, out var entry) && entry.ExpiresAt > now ? entry.Target : null;
        }
    }

    public bool IsCurrent(ActivationTarget target, PhoneCall call)
    {
        lock (_gate)
        {
            return target.Connection == _connection &&
                   (target.Kind != AppActivation.Call || (IsLive(call) && target.CallNumber == _callNumber));
        }
    }

    private static bool IsLive(PhoneCall call) => call.Phase is CallPhase.Ringing or CallPhase.Active;
}
