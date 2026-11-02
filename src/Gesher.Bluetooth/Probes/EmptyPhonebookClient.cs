using Gesher.Application.Ports;
using Gesher.Core.Contacts;

namespace Gesher.Bluetooth.Probes;

public sealed class EmptyPhonebookClient : IPhonebookClient
{
    public Task<IReadOnlyList<Contact>> FetchAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<Contact>>([]);
    }
}
