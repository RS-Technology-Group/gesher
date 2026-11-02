using Gesher.Core.Contacts;

namespace Gesher.Application.Ports;

public interface IPhonebookClient
{
    Task<IReadOnlyList<Contact>> FetchAsync(CancellationToken cancellationToken);
}
