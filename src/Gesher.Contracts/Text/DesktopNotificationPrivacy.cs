namespace Gesher.Contracts.Text;

public static class DesktopNotificationPrivacy
{
    public const string LockedAppBody = "New notification";
    public const string LockedCallSummary = "Phone";

    public static (string Summary, string Body) ForApp(
        bool screenLocked,
        string appDisplayName,
        string summary,
        string body)
    {
        string safeApp = PlainText.Sanitize(appDisplayName);
        if (string.IsNullOrWhiteSpace(safeApp))
        {
            safeApp = "Gesher";
        }

        if (screenLocked)
        {
            return (safeApp, LockedAppBody);
        }

        string safeSummary = PlainText.Sanitize(summary);
        string safeBody = PlainText.Sanitize(body);
        if (string.IsNullOrWhiteSpace(safeSummary))
        {
            safeSummary = safeApp;
        }

        return (safeSummary, safeBody);
    }

    public static (string Summary, string Body) ForCall(
        bool screenLocked,
        string callerLabel,
        string body)
    {
        string safeBody = PlainText.Sanitize(body);
        if (screenLocked)
        {
            return (LockedCallSummary, string.IsNullOrWhiteSpace(safeBody) ? "Incoming call" : safeBody);
        }

        string safeCaller = PlainText.Sanitize(callerLabel);
        if (string.IsNullOrWhiteSpace(safeCaller))
        {
            safeCaller = LockedCallSummary;
        }

        return (safeCaller, safeBody);
    }
}
