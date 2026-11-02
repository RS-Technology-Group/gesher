namespace Gesher.Core.Notifications;

public sealed class AncsNotification
{
    public AncsNotification(
        uint uid,
        byte categoryId,
        string appIdentifier,
        string title,
        string message,
        DateTimeOffset receivedAt)
    {
        Uid = uid;
        CategoryId = categoryId;
        AppIdentifier = appIdentifier ?? string.Empty;
        Title = title ?? string.Empty;
        Message = message ?? string.Empty;
        ReceivedAt = receivedAt;
    }

    public uint Uid { get; }

    public byte CategoryId { get; }

    public string AppIdentifier { get; }

    public string Title { get; }

    public string Message { get; }

    public DateTimeOffset ReceivedAt { get; }
}
