using Gesher.Application.Ports;
using Gesher.Core.Messages;

namespace Gesher.TestSupport;

public sealed class FixedMessageClient : IMessageClient
{
    private readonly IReadOnlyList<IncomingMessage> _messages;

    public FixedMessageClient(params IncomingMessage[] messages) => _messages = messages;

    public Task<IReadOnlyList<IncomingMessage>> FetchInboxAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_messages);
    }

    public bool SendResult { get; init; }

    public Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(SendResult);
    }
}
