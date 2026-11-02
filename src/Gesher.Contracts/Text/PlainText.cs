using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Gesher.Contracts.Text;

public static partial class PlainText
{
    public static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        string withoutTags = TagPattern().Replace(value, string.Empty);
        string decoded = WebUtility.HtmlDecode(withoutTags);
        StringBuilder builder = new(decoded.Length);
        foreach (char c in decoded)
        {
            if (c is '\n' or '\t' || !char.IsControl(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Trim();
    }

    public static bool LooksLikeHttpUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Contains("://", StringComparison.Ordinal) ||
               value.Contains("www.", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex("<[^>]*>", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();
}
