using Gesher.Core.Messages;

namespace Gesher.Application.Ports;

public interface IMessageClient
{
    Task<IReadOnlyList<IncomingMessage>> FetchInboxAsync(CancellationToken cancellationToken);

    Task<bool> SendSmsAsync(string recipient, string body, CancellationToken cancellationToken);
}
