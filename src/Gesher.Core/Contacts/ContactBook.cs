namespace Gesher.Core.Contacts;

public sealed class ContactBook
{
    public const int DefaultMaxContacts = 2000;

    private readonly int _maxContacts;
    private readonly List<Contact> _contacts = [];
    private readonly Dictionary<string, string> _numberToName = new(StringComparer.Ordinal);

    public ContactBook(int maxContacts = DefaultMaxContacts)
    {
        if (maxContacts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxContacts));
        }

        _maxContacts = maxContacts;
    }

    public int Count => _contacts.Count;

    public IReadOnlyList<Contact> Snapshot => _contacts.ToArray();

    public void ReplaceAll(IEnumerable<Contact> contacts)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        List<Contact> list = contacts.Take(_maxContacts).ToList();
        _contacts.Clear();
        _numberToName.Clear();
        foreach (Contact contact in list)
        {
            _contacts.Add(contact);
            foreach (string number in contact.PhoneNumbers)
            {
                IndexNumber(number, contact.DisplayName);
            }
        }
    }

    public void Clear()
    {
        _contacts.Clear();
        _numberToName.Clear();
    }

    public string? ResolveDisplayName(string phoneNumber)
    {
        if (!PhoneNumberNormalizer.TryNormalize(phoneNumber, out string normalized))
        {
            return null;
        }

        foreach (string candidate in Candidates(normalized))
        {
            if (_numberToName.TryGetValue(candidate, out string? name))
            {
                return name;
            }
        }

        return null;
    }

    private void IndexNumber(string number, string displayName)
    {
        if (!PhoneNumberNormalizer.TryNormalize(number, out string normalized))
        {
            return;
        }

        foreach (string candidate in Candidates(normalized))
        {
            _numberToName[candidate] = displayName;
        }
    }

    private static IEnumerable<string> Candidates(string normalized)
    {
        yield return normalized;
        if (normalized.StartsWith("+1", StringComparison.Ordinal) && normalized.Length == 12)
        {
            yield return normalized[2..];
        }
        else if (!normalized.StartsWith('+') && normalized.Length == 10)
        {
            yield return "+1" + normalized;
        }
    }
}
