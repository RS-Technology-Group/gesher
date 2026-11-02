using Gesher.Application.Messages;
using Gesher.Application.Notifications;
using Gesher.Application.Ports;
using Gesher.Core.Devices;
using Gesher.Core.Messages;
using Gesher.Core.Notifications;

namespace Gesher.Application.Tests.Messages;

public sealed class AncsMessageBridgeTests
{
    [Fact]
    public void MobileSmsNotification_BecomesInboxMessage()
    {
        DeviceId deviceId = DeviceId.FromBondKey("02:00:00:00:00:01");
        ExclusivePhoneRegistry registry = new();
        Assert.True(registry.TryRegister(deviceId, "iPhone"));
        MessageInbox inbox = new();
        MessageSyncService messages = new(new NullMessageClient(), inbox);
        AncsNotificationService notifications = new(new NotificationInbox(), new AppCatalog());
        _ = new AncsMessageBridge(notifications, messages, registry);

        Assert.True(notifications.TryAdd(new AncsNotification(
            42,
            1,
            "com.apple.MobileSMS",
            "Ada",
            "Hello from SMS",
            DateTimeOffset.UtcNow)));

        Assert.Single(inbox.Snapshot);
        IncomingMessage message = inbox.Snapshot[0];
        Assert.Equal("Ada", message.SenderAddress);
        Assert.Equal("Hello from SMS", message.Body);
        Assert.Equal("ancs:42", message.Handle);
    }

    [Fact]
    public void NonMessagingApp_IsIgnored()
    {
        DeviceId deviceId = DeviceId.FromBondKey("02:00:00:00:00:01");
        ExclusivePhoneRegistry registry = new();
        Assert.True(registry.TryRegister(deviceId, "iPhone"));
        MessageInbox inbox = new();
        MessageSyncService messages = new(new NullMessageClient(), inbox);
        AncsNotificationService notifications = new(new NotificationInbox(), new AppCatalog());
        _ = new AncsMessageBridge(notifications, messages, registry);

        Assert.True(notifications.TryAdd(new AncsNotification(
            7,
            1,
            "com.indeed.JobSearch",
            "Job",
            "alert",
            DateTimeOffset.UtcNow)));

        Assert.Empty(inbox.Snapshot);
    }

    private sealed class NullMessageClient : IMessageClient
    {
        public Task<IReadOnlyList<IncomingMessage>> FetchInboxAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<IncomingMessage>>([]);

        public Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken) =>
            Task.FromResult(false);
    }
}
