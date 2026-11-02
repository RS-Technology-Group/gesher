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

    public static string RowSubtitle(ContactDto contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        if (contact.PhoneNumbers.Count == 0)
        {
            return UiText.T("contacts.no_number");
        }

        string first = PlainText.Sanitize(contact.PhoneNumbers[0]);
        if (contact.PhoneNumbers.Count == 1)
        {
            return first;
        }

        return UiText.Tf("contacts.numbers", first, contact.PhoneNumbers.Count - 1);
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

    public static string PrimaryNumber(ContactDto contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return contact.PhoneNumbers.FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? string.Empty;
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
