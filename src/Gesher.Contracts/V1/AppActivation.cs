namespace Gesher.Contracts.V1;

/// <summary>How the daemon opens the app after a click on a desktop notification.</summary>
public static class AppActivation
{
    public const string Service = "dev.gesher.App";
    public const string Path = "/dev/gesher/App";

    /// <summary>Takes a random one-time code. It never carries message content or phone numbers.</summary>
    public const string OpenTargetAction = "open-target";

    /// <summary>The desktop is locked, its state is unknown or banners are off: open nothing.</summary>
    public const string None = "";
    public const string Status = "status";
    public const string Message = "message";
    public const string Notification = "notification";
    public const string Call = "call";
}
