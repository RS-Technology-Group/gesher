using System.Security.Cryptography;
using System.Text;

namespace Gesher.Core.Devices;

public sealed class DeviceId : IEquatable<DeviceId>
{
    private DeviceId(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static DeviceId FromBondKey(string bondKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bondKey);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(bondKey));
        return new DeviceId(Convert.ToHexString(hash));
    }

    public static DeviceId FromStoredHash(string hash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);
        if (hash.Length != 64 || !hash.All(Uri.IsHexDigit))
        {
            throw new ArgumentException("Stored device hash must be a 64-character hex digest.", nameof(hash));
        }

        return new DeviceId(hash.ToUpperInvariant());
    }

    public bool Equals(DeviceId? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => obj is DeviceId other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);

    public override string ToString() => Value;
}
