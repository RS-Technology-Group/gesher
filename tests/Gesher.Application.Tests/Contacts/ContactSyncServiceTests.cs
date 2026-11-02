using Gesher.Application.Contacts;
using Gesher.Core.Contacts;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Contacts;

public sealed class ContactSyncServiceTests
{
    [Fact]
    public async Task Sync_ReplacesBook_FromClient()
    {
        FixedPhonebookClient client = new(new Contact("Ada", ["+15550101000"]));
        ContactBook book = new();
        ContactSyncService sync = new(client, book);

        await sync.SyncAsync(CancellationToken.None);

        Assert.Equal(1, book.Count);
        Assert.Equal("Ada", book.ResolveDisplayName("+15550101000"));
        Assert.Equal(1, client.FetchCount);
    }

    [Fact]
    public async Task Clear_EmptiesBook()
    {
        ContactSyncService sync = new(
            new FixedPhonebookClient(new Contact("Ada", ["+15550101000"])),
            new ContactBook());
        await sync.SyncAsync(CancellationToken.None);

        sync.Clear();

        Assert.Equal(0, sync.Book.Count);
    }
}
