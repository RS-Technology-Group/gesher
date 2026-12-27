using Gesher.Application.Messages;
using Gesher.Application.Ports;
using Gesher.Core.Devices;
using Gesher.Core.Messages;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Messages;

public sealed class SentSmsTests
{
    private static readonly DeviceId Phone = DeviceId.FromBondKey("test-phone");
    private readonly FakeClock _clock = new(DateTimeOffset.UnixEpoch);

    [Fact]
    public async Task ConfirmedSends_AreDistinctAndPrivateToTheInbox()
    {
        MessageSyncService service = new(new Client(Task.FromResult(true)), new MessageInbox());
        int changes = 0;
        int broadcasts = 0;
        service.Changed += () => changes++;
        service.MessageAdded += _ => broadcasts++;
        for (int i = 0; i < 2; i++)
        {
            Assert.True(await service.SendSmsAsync(Phone, "+15550100", "Test 🙂", _clock, CancellationToken.None));
        }

        var items = service.Inbox.Snapshot;
        Assert.Equal(2, changes);
        Assert.Equal(0, broadcasts);
        Assert.Equal(2, items.Count);
        Assert.NotEqual(items[0].Handle, items[1].Handle);
        Assert.All(items, item =>
        {
            Assert.StartsWith("sent:", item.Handle);
            Assert.Equal("Test 🙂", item.Body);
            Assert.Equal("+15550100", item.SenderAddress);
            Assert.Equal(Phone, item.DeviceId);
            Assert.Equal(_clock.UtcNow, item.ReceivedAt);
        });
        service.Clear();
        Assert.Empty(service.Inbox.Snapshot);
    }

    [Fact]
    public async Task FailedSend_DoesNotCreateConversation()
    {
        MessageSyncService service = new(new Client(Task.FromResult(false)), new MessageInbox());
        Assert.False(await service.SendSmsAsync(Phone, "5550100", "Test", _clock, CancellationToken.None));
        Assert.Empty(service.Inbox.Snapshot);
    }

    [Fact]
    public async Task LateConfirmation_CannotRestoreClearedHistory()
    {
        TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        MessageSyncService service = new(new Client(completion.Task), new MessageInbox());
        Task<bool> send = service.SendSmsAsync(Phone, "5550100", "Test", _clock, CancellationToken.None);
        service.Clear();
        completion.SetResult(true);
        Assert.True(await send);
        Assert.Empty(service.Inbox.Snapshot);
    }

    private sealed class Client(Task<bool> result) : IMessageClient
    {
        public Task<IReadOnlyList<IncomingMessage>> FetchInboxAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<IncomingMessage>>([]);

        public Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken) => result;
    }
}
