using System.Globalization;

namespace Gesher.Core.Notifications;

public static class AncsEventParser
{
    public const byte EventAdded = 0;
    public const byte EventModified = 1;
    public const byte EventRemoved = 2;
    public const byte FlagPreExisting = 1 << 2;
    public const int NotificationSourceLength = 8;
    public const int MaxPayloadBytes = 4096;
    public const byte SeenApp = 1;
    public const byte SeenTitle = 2;
    public const byte SeenMessage = 4;
    public const byte SeenDate = 8;
    public const byte SeenRequested = SeenApp | SeenTitle | SeenMessage | SeenDate;
    private const string DateFormat = "yyyyMMdd'T'HHmmss";

    public static bool TryParseNotificationSource(
        ReadOnlySpan<byte> payload,
        out byte eventId,
        out byte eventFlags,
        out byte categoryId,
        out byte categoryCount,
        out uint notificationUid)
    {
        eventId = 0;
        eventFlags = 0;
        categoryId = 0;
        categoryCount = 0;
        notificationUid = 0;
        if (payload.Length < NotificationSourceLength || payload.Length > MaxPayloadBytes)
        {
            return false;
        }

        eventId = payload[0];
        if (eventId > EventRemoved)
        {
            return false;
        }

        eventFlags = payload[1];
        categoryId = payload[2];
        categoryCount = payload[3];
        notificationUid = BitConverter.ToUInt32(payload.Slice(4, 4));
        return true;
    }

    public static bool TryParseAttributeResponse(
        ReadOnlySpan<byte> payload,
        out uint notificationUid,
        out string appIdentifier,
        out string title,
        out string message,
        out DateTimeOffset? occurredAt,
        out byte seenAttributes,
        out bool truncated)
    {
        notificationUid = 0;
        appIdentifier = string.Empty;
        title = string.Empty;
        message = string.Empty;
        occurredAt = null;
        seenAttributes = 0;
        truncated = false;
        if (payload.Length < 5 || payload.Length > MaxPayloadBytes)
        {
            return false;
        }

        byte commandId = payload[0];
        if (commandId != 0)
        {
            return false;
        }

        notificationUid = BitConverter.ToUInt32(payload.Slice(1, 4));
        int offset = 5;
        while (offset + 3 <= payload.Length)
        {
            byte attributeId = payload[offset];
            ushort length = BitConverter.ToUInt16(payload.Slice(offset + 1, 2));
            offset += 3;
            if (offset + length > payload.Length)
            {
                truncated = true;
                return true;
            }

            string value = System.Text.Encoding.UTF8.GetString(payload.Slice(offset, length));
            offset += length;
            switch (attributeId)
            {
                case 0:
                    seenAttributes |= SeenApp;
                    appIdentifier = Truncate(value, 128);
                    break;
                case 1:
                    seenAttributes |= SeenTitle;
                    title = Truncate(value, 256);
                    break;
                case 3:
                    seenAttributes |= SeenMessage;
                    message = Truncate(value, MessageInboxLimit);
                    break;
                case 5:
                    seenAttributes |= SeenDate;
                    if (TryParseAncsDate(value, out DateTimeOffset parsed))
                    {
                        occurredAt = parsed;
                    }

                    break;
            }
        }

        return true;
    }

    /// <summary>True when a data chunk starts the answer about this app.</summary>
    public static bool StartsAppResponse(ReadOnlySpan<byte> chunk, string appIdentifier)
    {
        ReadOnlySpan<byte> expected = AncsCommands.BuildGetAppAttributes(appIdentifier).AsSpan()[..^1];
        return chunk.Length > 4 && chunk[..Math.Min(chunk.Length, expected.Length)]
            .SequenceEqual(expected[..Math.Min(chunk.Length, expected.Length)]);
    }

    /// <summary>False while more data is needed. An app without a name gives an empty one.</summary>
    public static bool TryParseAppName(ReadOnlySpan<byte> payload, string appIdentifier, out string name)
    {
        name = string.Empty;
        int offset = System.Text.Encoding.UTF8.GetByteCount(appIdentifier) + 2;
        if (!StartsAppResponse(payload, appIdentifier) || payload.Length < offset + 3)
        {
            return false;
        }

        ushort length = BitConverter.ToUInt16(payload.Slice(offset + 1, 2));
        if (payload.Length < offset + 3 + length)
        {
            return false;
        }

        if (payload[offset] == AncsCommands.AppAttributeDisplayName)
        {
            name = Truncate(System.Text.Encoding.UTF8.GetString(payload.Slice(offset + 3, length)), 64);
        }

        return true;
    }

    public static bool IsAttributeSetComplete(byte seenAttributes) =>
        (seenAttributes & SeenRequested) == SeenRequested;

    public static bool TryParseAncsDate(string value, out DateTimeOffset occurredAt)
    {
        occurredAt = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string trimmed = value.Trim();
        if (DateTime.TryParseExact(
                trimmed,
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces,
                out DateTime local))
        {
            occurredAt = new DateTimeOffset(local);
            return true;
        }

        if ((trimmed.EndsWith('Z') || trimmed.EndsWith('z')) &&
            DateTime.TryParseExact(
                trimmed[..^1],
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out DateTime utc))
        {
            occurredAt = new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
            return true;
        }

        return false;
    }

    private const int MessageInboxLimit = 1000;

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];
}
