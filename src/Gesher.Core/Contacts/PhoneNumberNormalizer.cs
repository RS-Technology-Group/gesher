using System.Text;

namespace Gesher.Core.Contacts;

public static class PhoneNumberNormalizer
{
    public static string Normalize(string raw)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(raw);
        StringBuilder builder = new(raw.Length);
        bool hasPlus = false;
        foreach (char c in raw.Trim())
        {
            if (c == '+' && builder.Length == 0)
            {
                hasPlus = true;
                continue;
            }

            if (char.IsAsciiDigit(c))
            {
                builder.Append(c);
            }
        }

        if (builder.Length == 0)
        {
            throw new ArgumentException("Phone number has no digits.", nameof(raw));
        }

        string digits = builder.ToString();
        return hasPlus ? "+" + digits : digits;
    }

    public static bool TryNormalize(string? raw, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        try
        {
            normalized = Normalize(raw);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
