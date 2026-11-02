namespace Gesher.Core.Devices;

public sealed class ExclusivePhoneRegistry
{
    private PhoneRegistration? _registration;

    public PhoneRegistration? Current => _registration;

    public bool HasRegistration => _registration is not null;

    public bool TryRegister(DeviceId deviceId, string displayName)
    {
        if (_registration is not null)
        {
            return false;
        }

        _registration = new PhoneRegistration(deviceId, displayName);
        return true;
    }

    public bool Accepts(DeviceId deviceId) =>
        _registration is not null && _registration.Accepts(deviceId);

    public void Forget() => _registration = null;

    public void Restore(PhoneRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        _registration = registration;
    }
}
