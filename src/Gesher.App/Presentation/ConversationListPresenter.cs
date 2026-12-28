using Gesher.App.Localization;
using Gesher.Contracts.Text;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class ConversationListPresenter
{
    public static IReadOnlyList<ConversationSummary> Build(IReadOnlyList<MessageDto> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        return messages
            .GroupBy(m => ConversationKey(m), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                MessageDto latest = g.OrderByDescending(m => m.ReceivedAt).ThenByDescending(m => m.Handle).First();
                bool unknown = g.Any(m => m.IsGroupUnknown) ||
                               string.IsNullOrWhiteSpace(latest.DisplayName) ||
                               LooksLikeRawAddress(latest.DisplayName);
                return new ConversationSummary(
                    Key: g.Key,
                    Title: Title(latest),
                    Preview: latest.IsOutgoing ? $"{UiText.T("msg.you")}: {Preview(latest.Body)}" : Preview(latest.Body),
                    ReceivedAt: latest.ReceivedAt,
                    MessageCount: g.Count(),
                    IsUnknown: unknown);
            })
            .OrderByDescending(c => c.ReceivedAt)
            .ThenBy(c => c.Title, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static ConversationSummary? FindByHandle(IReadOnlyList<MessageDto> messages, string handle)
    {
        ArgumentNullException.ThrowIfNull(messages);
        return messages.FirstOrDefault(m => string.Equals(m.Handle, handle, StringComparison.Ordinal)) is { } message
            ? Build(messages).FirstOrDefault(c =>
                string.Equals(c.Key, ConversationKey(message), StringComparison.OrdinalIgnoreCase))
            : null;
    }

    public static string RowSubtitle(ConversationSummary item, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(item);
        string when = NotificationFeedPresenter.FormatRelative(item.ReceivedAt, now);
        string preview = item.Preview;
        if (item.IsUnknown)
        {
            preview = string.IsNullOrWhiteSpace(preview) ? UiText.T("msg.unknown_sender") : preview;
        }

        return string.IsNullOrWhiteSpace(when)
            ? preview
            : $"{when}\n{preview}";
    }

    public static string EmptyTitle(bool phoneConnected) =>
        phoneConnected ? UiText.T("msg.empty_title") : UiText.T("feed.phone_disconnected");

    public static string EmptyDescription(bool phoneConnected) =>
        phoneConnected
            ? UiText.T("msg.empty_desc")
            : UiText.T("msg.connect");

    public static string KeyFor(MessageDto message) => ConversationKey(message);

    public static IReadOnlyList<MessageDto> Thread(IReadOnlyList<MessageDto> messages, string conversationKey)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentException.ThrowIfNullOrWhiteSpace(conversationKey);
        return messages
            .Where(m => string.Equals(ConversationKey(m), conversationKey, StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.ReceivedAt)
            .ThenBy(m => m.Handle, StringComparer.Ordinal)
            .ToArray();
    }

    public static string ThreadRowTitle(MessageDto message)
    {
        ArgumentNullException.ThrowIfNull(message);
        string body = PlainText.Sanitize(message.Body);
        if (!string.IsNullOrWhiteSpace(body))
        {
            return body;
        }

        return UiText.T("msg.empty_body");
    }

    public static string ThreadRowSubtitle(MessageDto message, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(message);
        string time = NotificationFeedPresenter.FormatRelative(message.ReceivedAt, now);
        return message.IsOutgoing ? $"{UiText.T("msg.you")} · {time}" : time;
    }

    public static string ThreadAvatarText(MessageDto message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return message.IsOutgoing ? UiText.T("msg.you") : Title(message);
    }

    private static string ConversationKey(MessageDto message)
    {
        if (!string.IsNullOrWhiteSpace(message.SenderAddress))
        {
            string address = message.SenderAddress.Trim();
            if (address.All(c => char.IsAsciiDigit(c) || c is '+' or ' ' or '(' or ')' or '-' or '.')
                && address.Any(char.IsAsciiDigit))
            {
                return (address.StartsWith('+') ? "+" : "") + new string(address.Where(char.IsAsciiDigit).ToArray());
            }

            return address;
        }

        return string.IsNullOrWhiteSpace(message.DisplayName)
            ? message.Handle
            : message.DisplayName.Trim();
    }

    private static string Title(MessageDto latest)
    {
        string name = PlainText.Sanitize(latest.DisplayName);
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        string address = PlainText.Sanitize(latest.SenderAddress);
        if (!string.IsNullOrWhiteSpace(address))
        {
            return address;
        }

        return UiText.T("msg.unknown");
    }

    private static string Preview(string body)
    {
        string trimmed = PlainText.Sanitize(body);
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return UiText.T("msg.empty_body");
        }

        return trimmed.Length <= 100 ? trimmed : trimmed[..99].TrimEnd() + "…";
    }

    private static bool LooksLikeRawAddress(string value)
    {
        string text = value.Trim();
        if (text.StartsWith('+') && text.Skip(1).All(char.IsDigit))
        {
            return true;
        }

        return text.All(c => char.IsDigit(c) || c is ' ' or '-' or '(' or ')');
    }
}

public sealed record ConversationSummary(
    string Key,
    string Title,
    string Preview,
    DateTimeOffset ReceivedAt,
    int MessageCount,
    bool IsUnknown);
