using System.Globalization;
using System.Text;
using Gesher.Core.Contacts;

namespace Gesher.Core.Messages;

public static class BMessageWriter
{
    public const int MaxBodyBytes = 2048;

    public static string BuildSms(string recipient, string body)
    {
        if (!PhoneNumberNormalizer.TryNormalize(recipient, out string tel))
        {
            throw new ArgumentException("Invalid recipient.", nameof(recipient));
        }

        ArgumentNullException.ThrowIfNull(body);
        string text = SanitizeBody(body);
        if (text.Length == 0)
        {
            throw new ArgumentException("Body is empty.", nameof(body));
        }

        if (Encoding.UTF8.GetByteCount(text) > MaxBodyBytes)
        {
            throw new ArgumentException("Body is too large.", nameof(body));
        }

        string msgContent = "BEGIN:MSG\r\n" + text + "\r\nEND:MSG";
        int length = Encoding.UTF8.GetByteCount(msgContent);
        StringBuilder builder = new(320 + text.Length);
        AppendLine(builder, "BEGIN:BMSG");
        AppendLine(builder, "VERSION:1.0");
        AppendLine(builder, "STATUS:READ");
        AppendLine(builder, "TYPE:SMS_GSM");
        AppendLine(builder, "FOLDER:telecom/msg/outbox");
        AppendLine(builder, "BEGIN:VCARD");
        AppendLine(builder, "VERSION:2.1");
        AppendLine(builder, "N:");
        AppendLine(builder, "TEL:");
        AppendLine(builder, "END:VCARD");
        AppendLine(builder, "BEGIN:BENV");
        AppendLine(builder, "BEGIN:VCARD");
        AppendLine(builder, "VERSION:2.1");
        AppendLine(builder, "N:");
        AppendLine(builder, "TEL:" + tel);
        AppendLine(builder, "END:VCARD");
        AppendLine(builder, "BEGIN:BBODY");
        AppendLine(builder, "CHARSET:UTF-8");
        AppendLine(builder, "LENGTH:" + length.ToString(CultureInfo.InvariantCulture));
        builder.Append(msgContent);
        builder.Append("\r\n");
        AppendLine(builder, "END:BBODY");
        AppendLine(builder, "END:BENV");
        AppendLine(builder, "END:BMSG");
        return builder.ToString();
    }

    private static string SanitizeBody(string body)
    {
        string text = body.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        if (text.Length == 0)
        {
            return string.Empty;
        }

        StringBuilder lines = new(text.Length + 8);
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (IsStructural(line))
            {
                lines.Append(' ');
            }

            lines.Append(line);
            lines.Append('\n');
        }

        return lines.ToString().TrimEnd('\n');
    }

    private static bool IsStructural(string line)
    {
        ReadOnlySpan<char> span = line.AsSpan().TrimStart();
        return span.StartsWith("BEGIN:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("END:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("VERSION:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("STATUS:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("TYPE:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("FOLDER:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("LENGTH:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("CHARSET:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("TEL:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("EMAIL:", StringComparison.OrdinalIgnoreCase) ||
               span.StartsWith("N:", StringComparison.OrdinalIgnoreCase);
    }

    private static void AppendLine(StringBuilder builder, string line)
    {
        builder.Append(line);
        builder.Append("\r\n");
    }
}
