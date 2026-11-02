namespace Gesher.Core.Adapters;

public readonly struct AdapterClass : IEquatable<AdapterClass>
{
    public const uint RecommendedComputerLaptop = 0x7c010c;
    private const byte MajorComputer = 1;

    public AdapterClass(uint value) => Value = value;

    public uint Value { get; }

    public byte MajorDeviceClass => (byte)((Value >> 8) & 0x1F);

    public bool IsComputer => MajorDeviceClass == MajorComputer;

    public bool Equals(AdapterClass other) => Value == other.Value;

    public override bool Equals(object? obj) => obj is AdapterClass other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => $"0x{Value:x8}";
}
