namespace Gesher.Core.Messages;

public sealed class MessageInbox
{
    public const int DefaultMaxMessages = 500;
    public const int MaxBodyChars = 4000;

    private readonly int _maxMessages;
    private readonly List<IncomingMessage> _messages = [];
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    public MessageInbox(int maxMessages = DefaultMaxMessages)
    {
        if (maxMessages < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxMessages));
        }

        _maxMessages = maxMessages;
    }

    public int Count => _messages.Count;

    public IReadOnlyList<IncomingMessage> Snapshot => _messages.ToArray();

    public bool TryAdd(IncomingMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!_keys.Add(message.Key))
        {
            return false;
        }

        _messages.Add(message);
        TrimToMax();
        return true;
    }

    public bool TryUpsert(IncomingMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (_keys.Add(message.Key))
        {
            _messages.Add(message);
            TrimToMax();
            return true;
        }

        int index = _messages.FindIndex(item => string.Equals(item.Key, message.Key, StringComparison.Ordinal));
        if (index < 0)
        {
            _keys.Remove(message.Key);
            _messages.Add(message);
            _keys.Add(message.Key);
            TrimToMax();
            return true;
        }

        IncomingMessage existing = _messages[index];
        if (string.Equals(existing.SenderAddress, message.SenderAddress, StringComparison.Ordinal) &&
            string.Equals(existing.Body, message.Body, StringComparison.Ordinal) &&
            existing.ReceivedAt == message.ReceivedAt)
        {
            return false;
        }

        _messages[index] = message;
        return true;
    }

    private void TrimToMax()
    {
        while (_messages.Count > _maxMessages)
        {
            IncomingMessage oldest = _messages[0];
            _messages.RemoveAt(0);
            _keys.Remove(oldest.Key);
        }
    }

    public int Merge(IEnumerable<IncomingMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        int added = 0;
        foreach (IncomingMessage message in messages)
        {
            if (TryAdd(message))
            {
                added++;
            }
        }

        return added;
    }

    public bool RemoveByHandle(string handle)
    {
        if (string.IsNullOrWhiteSpace(handle))
        {
            return false;
        }

        for (int i = 0; i < _messages.Count; i++)
        {
            if (!string.Equals(_messages[i].Handle, handle, StringComparison.Ordinal))
            {
                continue;
            }

            _keys.Remove(_messages[i].Key);
            _messages.RemoveAt(i);
            return true;
        }

        return false;
    }

    public void Clear()
    {
        _messages.Clear();
        _keys.Clear();
    }
}
