namespace Gesher.Core.Notifications;

public sealed class AncsNotification
{
    public AncsNotification(
        uint uid,
        byte categoryId,
        string appIdentifier,
        string title,
        string message,
        DateTimeOffset receivedAt,
        bool preExisting = false)
    {
        Uid = uid;
        CategoryId = categoryId;
        AppIdentifier = appIdentifier ?? string.Empty;
        Title = title ?? string.Empty;
        Message = message ?? string.Empty;
        ReceivedAt = receivedAt;
        PreExisting = preExisting;
    }

    public uint Uid { get; }

    public byte CategoryId { get; }

    public string AppIdentifier { get; }

    public string Title { get; }

    public string Message { get; }

    public DateTimeOffset ReceivedAt { get; }

    /// <summary>It was already on the iPhone when Gesher connected, so it is not news.</summary>
    public bool PreExisting { get; }

    public bool HasSameContent(AncsNotification other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Uid == other.Uid &&
               CategoryId == other.CategoryId &&
               string.Equals(AppIdentifier, other.AppIdentifier, StringComparison.Ordinal) &&
               string.Equals(Title, other.Title, StringComparison.Ordinal) &&
               string.Equals(Message, other.Message, StringComparison.Ordinal);
    }
}
