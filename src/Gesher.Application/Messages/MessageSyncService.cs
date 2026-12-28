using Gesher.Application.Ports;
using Gesher.Core.Messages;
using Gesher.Core.Devices;

namespace Gesher.Application.Messages;

public sealed class MessageSyncService
{
    private readonly object _sendGate = new();
    private long _generation;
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
        lock (_sendGate)
        {
            // Invalidate pending sends even when this is the first message.
            _generation++;
            if (_inbox.Count == 0)
            {
                return;
            }

            _inbox.Clear();
        }

        Changed?.Invoke();
    }

    public async Task<bool> SendSmsAsync(DeviceId deviceId, string recipient, string body,
        IClock clock, CancellationToken cancellationToken)
    {
        long generation;
        lock (_sendGate)
        {
            generation = _generation;
        }

        if (!await _client.SendSmsAsync(recipient, body, cancellationToken))
        {
            return false;
        }

        lock (_sendGate)
        {
            if (generation != _generation)
            {
                return true;
            }

            _inbox.TryAdd(new IncomingMessage(deviceId, $"sent:{Guid.NewGuid():N}", recipient,
                body.Trim(), clock.UtcNow, isGroupUnknown: false));
        }

        // Only signal the count change. The sending UI reads the body via GetMessages.
        Changed?.Invoke();
        return true;
    }
}
