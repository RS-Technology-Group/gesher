using Gesher.Application.Ports;
using Gesher.Core.Contacts;

namespace Gesher.TestSupport;

public sealed class FixedPhonebookClient : IPhonebookClient
{
    private readonly IReadOnlyList<Contact> _contacts;

    public FixedPhonebookClient(params Contact[] contacts) => _contacts = contacts;

    public int FetchCount { get; private set; }

    public Task<IReadOnlyList<Contact>> FetchAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        FetchCount++;
        return Task.FromResult(_contacts);
    }
}
