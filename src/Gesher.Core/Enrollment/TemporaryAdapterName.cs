namespace Gesher.Core.Enrollment;

public sealed class TemporaryAdapterName
{
    public TemporaryAdapterName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!value.StartsWith("Gesher-", StringComparison.Ordinal))
        {
            throw new ArgumentException("Temporary adapter name must start with Gesher-.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    public static bool IsTemporaryAlias(string? alias) =>
        !string.IsNullOrWhiteSpace(alias) &&
        alias.StartsWith("Gesher-", StringComparison.Ordinal);

    public override string ToString() => Value;
}
