using Gesher.Core.Devices;

namespace Gesher.Application.Ports;

public interface IPhoneRegistrationStore
{
    Task<PhoneRegistration?> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(PhoneRegistration registration, CancellationToken cancellationToken);

    Task ClearAsync(CancellationToken cancellationToken);
}
