using Gesher.Application.Ports;
using Gesher.Core.Devices;

namespace Gesher.TestSupport;

public sealed class InMemoryPhoneRegistrationStore : IPhoneRegistrationStore
{
    private PhoneRegistration? _registration;

    public Task<PhoneRegistration?> LoadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_registration);

    public Task SaveAsync(PhoneRegistration registration, CancellationToken cancellationToken)
    {
        _registration = registration;
        return Task.CompletedTask;
    }

    public Task ClearAsync(CancellationToken cancellationToken)
    {
        _registration = null;
        return Task.CompletedTask;
    }
}
