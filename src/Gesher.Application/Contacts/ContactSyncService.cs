using Gesher.Application.Ports;
using Gesher.Core.Contacts;

namespace Gesher.Application.Contacts;

public sealed class ContactSyncService
{
    private readonly IPhonebookClient _phonebookClient;
    private readonly ContactBook _book;

    public ContactSyncService(IPhonebookClient phonebookClient, ContactBook book)
    {
        _phonebookClient = phonebookClient ?? throw new ArgumentNullException(nameof(phonebookClient));
        _book = book ?? throw new ArgumentNullException(nameof(book));
    }

    public ContactBook Book => _book;

    public event Action? Changed;

    public async Task SyncAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Contact> contacts = await _phonebookClient.FetchAsync(cancellationToken);
        _book.ReplaceAll(contacts);
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (_book.Count == 0)
        {
            return;
        }

        _book.Clear();
        Changed?.Invoke();
    }
}
