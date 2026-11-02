namespace Gesher.Application.Session;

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
        if (!_phoneConnected && !_userSuspended)
        {
            return;
        }

        _phoneConnected = false;
        _userSuspended = false;
        Changed?.Invoke();
    }
}
