using System.Text;

namespace Gesher.Core.Contacts;

public static class VCardParser
{
    public const int MaxInputBytes = 512 * 1024;
    public const int MaxNameLength = 128;
    public const int MaxNumbersPerContact = 8;

    public static IReadOnlyList<Contact> Parse(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (Encoding.UTF8.GetByteCount(input) > MaxInputBytes)
        {
            throw new ArgumentException("vCard payload exceeds size limit.", nameof(input));
        }

        List<Contact> contacts = [];
        string? displayName = null;
        List<string> numbers = [];
        bool inCard = false;

        foreach (string rawLine in input.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            string line = Unfold(rawLine);
            if (line.Length == 0)
            {
                continue;
            }

            string upper = line.ToUpperInvariant();
            if (upper == "BEGIN:VCARD")
            {
                inCard = true;
                displayName = null;
                numbers = [];
                continue;
            }

            if (!inCard)
            {
                continue;
            }

            if (upper == "END:VCARD")
            {
                TryAdd(contacts, displayName, numbers);
                inCard = false;
                continue;
            }

            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            string keyPart = line[..colon];
            string value = line[(colon + 1)..].Trim();
            string key = keyPart.Split(';', 2)[0].ToUpperInvariant();

            if (key == "FN" && !string.IsNullOrWhiteSpace(value))
            {
                displayName = Truncate(value, MaxNameLength);
            }
            else if (key == "N" && displayName is null)
            {
                displayName = Truncate(FromStructuredName(value), MaxNameLength);
            }
            else if (key == "TEL" && numbers.Count < MaxNumbersPerContact)
            {
                if (PhoneNumberNormalizer.TryNormalize(value, out string normalized) &&
                    !numbers.Contains(normalized, StringComparer.Ordinal))
                {
                    numbers.Add(normalized);
                }
            }
        }

        return contacts;
    }

    private static void TryAdd(List<Contact> contacts, string? displayName, List<string> numbers)
    {
        if (string.IsNullOrWhiteSpace(displayName) || numbers.Count == 0)
        {
            return;
        }

        contacts.Add(new Contact(displayName, numbers.ToArray()));
    }

    private static string FromStructuredName(string value)
    {
        string[] parts = value.Split(';');
        string family = parts.Length > 0 ? parts[0].Trim() : string.Empty;
        string given = parts.Length > 1 ? parts[1].Trim() : string.Empty;
        if (given.Length == 0)
        {
            return family;
        }

        if (family.Length == 0)
        {
            return given;
        }

        return $"{given} {family}";
    }

    private static string Unfold(string line) => line.TrimStart();

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];
}
