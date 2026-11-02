using System.Globalization;
using System.Text;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;

namespace Gesher.Core.Messages;

public static class BMessageParser
{
    public const int MaxInputBytes = 64 * 1024;

    public static IncomingMessage? TryParse(DeviceId deviceId, string handle, string input, DateTimeOffset fallbackReceivedAt)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(handle);
        ArgumentNullException.ThrowIfNull(input);
        if (Encoding.UTF8.GetByteCount(input) > MaxInputBytes)
        {
            return null;
        }

        string text = input.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (!ContainsToken(text, "BEGIN:BMSG"))
        {
            return null;
        }

        string? sender = null;
        string? body = null;
        DateTimeOffset? timestamp = null;
        bool isGroup = false;
        bool inVcard = false;
        bool inBody = false;
        StringBuilder bodyBuilder = new();

        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.TrimEnd('\r');
            string upper = line.ToUpperInvariant();

            if (IsSection(upper, "BEGIN:VCARD"))
            {
                inVcard = true;
                continue;
            }

            if (IsSection(upper, "END:VCARD"))
            {
                inVcard = false;
                continue;
            }

            if (inVcard)
            {
                TryCaptureSender(line, upper, ref sender);
                continue;
            }

            if (IsSection(upper, "BEGIN:MSG"))
            {
                inBody = true;
                bodyBuilder.Clear();
                continue;
            }

            if (IsSection(upper, "END:MSG"))
            {
                inBody = false;
                body = Truncate(bodyBuilder.ToString().Trim());
                continue;
            }

            if (inBody)
            {
                AppendBodyLine(bodyBuilder, line);
                continue;
            }

            if (TryParseTimestamp(line, upper, out DateTimeOffset parsed))
            {
                timestamp = parsed;
                continue;
            }

            if (IsGroupType(upper, line))
            {
                isGroup = true;
            }
        }

        if (string.IsNullOrWhiteSpace(sender) || body is null)
        {
            return null;
        }

        bool isGroupUnknown = isGroup || ContainsToken(text, "PARTID");

        return new IncomingMessage(
            deviceId,
            handle,
            sender,
            body,
            timestamp ?? fallbackReceivedAt,
            isGroupUnknown);
    }

    private static bool ContainsToken(string text, string token) =>
        token.Length != 0 && text.Contains(token, StringComparison.OrdinalIgnoreCase);

    private static bool IsSection(string upper, string token) =>
        token.Length != 0 && upper.StartsWith(token, StringComparison.Ordinal);

    private static void TryCaptureSender(string line, string upper, ref string? sender)
    {
        if (sender is not null)
        {
            return;
        }

        if (!upper.StartsWith("TEL:", StringComparison.Ordinal) &&
            !upper.StartsWith("TEL;", StringComparison.Ordinal))
        {
            return;
        }

        int colon = line.IndexOf(':');
        if (colon < 1)
        {
            return;
        }

        if (PhoneNumberNormalizer.TryNormalize(line[(colon + 1)..], out string normalized))
        {
            sender = normalized;
        }
    }

    private static void AppendBodyLine(StringBuilder bodyBuilder, string line)
    {
        if (bodyBuilder.Length != 0)
        {
            bodyBuilder.Append('\n');
        }

        bodyBuilder.Append(line);
    }

    private static bool TryParseTimestamp(string line, string upper, out DateTimeOffset parsed)
    {
        parsed = default;
        bool isDatetime = upper.StartsWith("DATETIME:", StringComparison.Ordinal);
        bool isIrmc = upper.StartsWith("X-IRMC-DATETIME:", StringComparison.Ordinal);
        if (!isDatetime && !isIrmc)
        {
            return false;
        }

        int colon = line.LastIndexOf(':');
        if (colon < 1)
        {
            return false;
        }

        return DateTimeOffset.TryParseExact(
            line[(colon + 1)..].Trim(),
            ["yyyyMMddTHHmmss", "yyyyMMddTHHmmssZ"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out parsed);
    }

    private static bool IsGroupType(string upper, string line) =>
        upper.StartsWith("TYPE:", StringComparison.Ordinal) &&
        line.Contains("GROUP", StringComparison.OrdinalIgnoreCase);

    private static string Truncate(string value) =>
        value.Length > MessageInbox.MaxBodyChars
            ? value[..MessageInbox.MaxBodyChars]
            : value;
}
