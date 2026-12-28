using Gesher.Application.Localization;
using Gesher.Contracts.Text;

namespace Gesher.Daemon.Notifications;

internal static class DesktopNotificationPrivacy
{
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
            return (safeApp, BannerText.NewNotifications(1));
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
            return (BannerText.Phone, string.IsNullOrWhiteSpace(safeBody) ? BannerText.IncomingCall : safeBody);
        }

        string safeCaller = PlainText.Sanitize(callerLabel);
        if (string.IsNullOrWhiteSpace(safeCaller))
        {
            safeCaller = BannerText.Phone;
        }

        return (safeCaller, safeBody);
    }
}
