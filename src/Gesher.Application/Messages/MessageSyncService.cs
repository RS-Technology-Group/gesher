using Gesher.Application.Ports;
using Gesher.Core.Messages;

namespace Gesher.Application.Messages;

public sealed class MessageSyncService
{
    private readonly IMessageClient _client;
    private readonly MessageInbox _inbox;

    public MessageSyncService(IMessageClient client, MessageInbox inbox)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _inbox = inbox ?? throw new ArgumentNullException(nameof(inbox));
    }

    public MessageInbox Inbox => _inbox;

    public event Action? Changed;

    public event Action<IncomingMessage>? MessageAdded;

    public async Task SyncAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<IncomingMessage> messages = await _client.FetchInboxAsync(cancellationToken);
        foreach (IncomingMessage message in messages)
        {
            TryAddLocal(message);
        }

        Changed?.Invoke();
    }

    public bool TryAddLocal(IncomingMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!_inbox.TryAdd(message))
        {
            return false;
        }

        MessageAdded?.Invoke(message);
        Changed?.Invoke();
        return true;
    }

    public bool TryUpsertLocal(IncomingMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!_inbox.TryUpsert(message))
        {
            return false;
        }

        MessageAdded?.Invoke(message);
        Changed?.Invoke();
        return true;
    }

    public void Clear()
    {
        if (_inbox.Count == 0)
        {
            return;
        }

        _inbox.Clear();
        Changed?.Invoke();
    }

    public Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken) =>
        _client.SendSmsAsync(recipient, body, cancellationToken);
}
