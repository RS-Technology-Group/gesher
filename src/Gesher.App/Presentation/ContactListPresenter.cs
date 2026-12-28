using Gesher.App.Localization;
using Gesher.Contracts.Text;
using Gesher.Contracts.V1;

namespace Gesher.App.Presentation;

public static class ContactListPresenter
{
    public static string RowTitle(ContactDto contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        string name = PlainText.Sanitize(contact.DisplayName);
        return string.IsNullOrWhiteSpace(name) ? UiText.T("contacts.unnamed") : name;
    }

    public static IReadOnlyList<string> Numbers(ContactDto contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return contact.PhoneNumbers
            .Where(number => !string.IsNullOrWhiteSpace(number))
            .Select(number => number.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    // Only format unambiguous international numbers. Keep the original for calls and SMS.
    public static string DisplayNumber(string number)
    {
        ArgumentNullException.ThrowIfNull(number);
        if (number.Length is < 12 or > 14 || number[0] != '+' ||
            number.AsSpan(1).ContainsAnyExceptInRange('0', '9'))
        {
            return number;
        }

        return number switch
        {
            { Length: 12 } when number.StartsWith("+1", StringComparison.Ordinal) =>
                $"+1 ({number[2..5]}) {number[5..8]}-{number[8..]}",
            { Length: 13 or 14 } when number.StartsWith("+55", StringComparison.Ordinal) =>
                $"+55 ({number[3..5]}) {number[5..^4]}-{number[^4..]}",
            _ => number
        };
    }

    public static string EmptyTitle(bool phoneConnected, bool needsAuth) =>
        needsAuth
            ? UiText.T("contacts.needs_auth_title")
            : phoneConnected
                ? UiText.T("contacts.empty_title")
                : UiText.T("feed.phone_disconnected");

    public static string EmptyDescription(bool phoneConnected, bool needsAuth)
    {
        if (needsAuth)
        {
            return UiText.T("guide.contacts");
        }

        return phoneConnected
            ? UiText.T("contacts.empty_desc")
            : UiText.T("contacts.connect");
    }

    public static IReadOnlyList<ContactDto> Filter(IReadOnlyList<ContactDto> contacts, string? query)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        if (string.IsNullOrWhiteSpace(query))
        {
            return contacts;
        }

        string needle = query.Trim();
        return contacts.Where(c => Matches(c, needle)).ToArray();
    }

    public static string EmptyFilterTitle() => UiText.T("contacts.filter_empty_title");

    public static string EmptyFilterDescription() => UiText.T("contacts.filter_empty_desc");

    private static bool Matches(ContactDto contact, string needle)
    {
        string name = PlainText.Sanitize(contact.DisplayName);
        if (name.Contains(needle, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (string number in contact.PhoneNumbers)
        {
            string phone = PlainText.Sanitize(number);
            if (phone.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string digitsNeedle = OnlyDigits(needle);
            string digitsPhone = OnlyDigits(phone);
            if (digitsNeedle.Length > 0 &&
                digitsPhone.Contains(digitsNeedle, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string OnlyDigits(string value)
    {
        char[] buffer = new char[value.Length];
        int n = 0;
        foreach (char c in value)
        {
            if (char.IsDigit(c))
            {
                buffer[n++] = c;
            }
        }

        return n == 0 ? string.Empty : new string(buffer, 0, n);
    }
}
