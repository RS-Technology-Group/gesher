namespace Gesher.Contracts.V1;

public sealed class ContactDto
{
    public string DisplayName { get; init; } = string.Empty;

    public IReadOnlyList<string> PhoneNumbers { get; init; } = [];
}
