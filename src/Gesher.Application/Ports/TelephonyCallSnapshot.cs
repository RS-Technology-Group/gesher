namespace Gesher.Application.Ports;

public enum TelephonyCallKind
{
    None = 0,
    Incoming = 1,
    Active = 2
}

public sealed record TelephonyCallSnapshot(TelephonyCallKind Kind, string RemoteLabel);
