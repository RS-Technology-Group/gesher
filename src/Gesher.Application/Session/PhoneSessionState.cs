namespace Gesher.Application.Session;

public enum PhoneLinkChange { Connected, Disconnected, Reset }

public sealed class PhoneSessionState
{
    private bool _phoneConnected;
    private bool _userSuspended;

    public bool PhoneConnected => _phoneConnected;

    /// <summary>
    /// User clicked Disconnect: stay offline until explicit Connect, even if BlueZ still reports linked.
    /// </summary>
    public bool UserSuspended => _userSuspended;

    public event Action? Changed;

    // A reset cancels pending link notifications even if the phone was already offline.
    public event Action<PhoneLinkChange>? LinkChanged;

    public void SetConnected(bool connected)
    {
        if (_phoneConnected == connected)
        {
            return;
        }

        _phoneConnected = connected;
        if (connected)
        {
            _userSuspended = false;
        }

        LinkChanged?.Invoke(connected ? PhoneLinkChange.Connected : PhoneLinkChange.Disconnected);
        Changed?.Invoke();
    }

    public void SuspendByUser()
    {
        bool changed = false;
        if (_phoneConnected)
        {
            _phoneConnected = false;
            changed = true;
        }

        if (!_userSuspended)
        {
            _userSuspended = true;
            changed = true;
        }

        LinkChanged?.Invoke(PhoneLinkChange.Reset);
        if (changed)
        {
            Changed?.Invoke();
        }
    }

    public void ResumeByUser()
    {
        if (!_userSuspended)
        {
            return;
        }

        _userSuspended = false;
        Changed?.Invoke();
    }

    public void Clear()
    {
        bool changed = _phoneConnected || _userSuspended;
        _phoneConnected = false;
        _userSuspended = false;
        LinkChanged?.Invoke(PhoneLinkChange.Reset);
        if (changed)
        {
            Changed?.Invoke();
        }
    }
}
