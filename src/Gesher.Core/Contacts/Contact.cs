namespace Gesher.Core.Contacts;

public sealed class Contact
{
    public Contact(string displayName, IReadOnlyList<string> phoneNumbers)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(phoneNumbers);
        if (phoneNumbers.Count == 0)
        {
            throw new ArgumentException("Contact requires at least one phone number.", nameof(phoneNumbers));
        }

        DisplayName = displayName.Trim();
        PhoneNumbers = phoneNumbers;
    }

    public string DisplayName { get; }

    public IReadOnlyList<string> PhoneNumbers { get; }
}
