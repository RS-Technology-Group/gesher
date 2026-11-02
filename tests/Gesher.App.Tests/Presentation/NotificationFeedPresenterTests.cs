using Gesher.App.Presentation;
using Gesher.Contracts.V1;

namespace Gesher.App.Tests.Presentation;

public sealed class NotificationFeedPresenterTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 23, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Filter_OrdersNewestFirst()
    {
        NotificationDto older = Item(1, "com.apple.MobileSMS", "Messages", "A", Now.AddMinutes(-10));
        NotificationDto newer = Item(2, "net.whatsapp.WhatsApp", "WhatsApp", "B", Now.AddMinutes(-1));
        IReadOnlyList<NotificationDto> filtered = NotificationFeedPresenter.Filter([older, newer], null);

        Assert.Equal([2u, 1u], filtered.Select(n => n.Uid).ToArray());
    }

    [Fact]
    public void Filter_ByAppIdentifier()
    {
        NotificationDto sms = Item(1, "com.apple.MobileSMS", "Messages", "Hi", Now);
        NotificationDto wa = Item(2, "net.whatsapp.WhatsApp", "WhatsApp", "Yo", Now);
        IReadOnlyList<NotificationDto> filtered =
            NotificationFeedPresenter.Filter([sms, wa], "net.whatsapp.WhatsApp");

        Assert.Single(filtered);
        Assert.Equal(2u, filtered[0].Uid);
    }

    [Fact]
    public void AppFilters_IncludesAllAndSortedApps()
    {
        NotificationDto[] items =
        [
            Item(1, "net.whatsapp.WhatsApp", "WhatsApp", "a", Now),
            Item(2, "com.apple.MobileSMS", "Messages", "b", Now),
            Item(3, "net.whatsapp.WhatsApp", "WhatsApp", "c", Now)
        ];

        IReadOnlyList<AppFilterOption> filters = NotificationFeedPresenter.AppFilters(items);

        Assert.Equal(NotificationFeedPresenter.AllAppsId, filters[0].AppIdentifier);
        Assert.Equal("All apps", filters[0].Label);
        Assert.Equal(["Messages", "WhatsApp"], filters.Skip(1).Select(f => f.Label).ToArray());
    }

    [Fact]
    public void RowTitle_PrefersTitleThenMessage()
    {
        Assert.Equal(
            "Ada",
            NotificationFeedPresenter.RowTitle(Item(1, "x", "App", "Ada", Now, "body")));
        Assert.Equal(
            "body only",
            NotificationFeedPresenter.RowTitle(Item(1, "x", "App", "", Now, "body only")));
    }

    [Fact]
    public void RowSubtitle_IncludesAppTimeAndBody()
    {
        NotificationDto item = Item(
            1,
            "net.whatsapp.WhatsApp",
            "WhatsApp",
            "Ada",
            Now.AddMinutes(-3),
            "Photo");
        string subtitle = NotificationFeedPresenter.RowSubtitle(item, Now);

        Assert.Contains("WhatsApp", subtitle, StringComparison.Ordinal);
        Assert.Contains("3 min ago", subtitle, StringComparison.Ordinal);
        Assert.Contains("Photo", subtitle, StringComparison.Ordinal);
    }

    [Fact]
    public void RowSubtitle_UsesFriendlyAppName()
    {
        NotificationDto item = Item(
            1,
            "com.indeed.JobSearch",
            "Indeed",
            "UNITED STATES - PRACTICE 1 - RESULTS",
            Now.AddMinutes(-5),
            "Senior .NET Software Engineer");
        string subtitle = NotificationFeedPresenter.RowSubtitle(item, Now);
        Assert.Contains("Indeed", subtitle, StringComparison.Ordinal);
        Assert.DoesNotContain("com.indeed", subtitle, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyState_DependsOnConnectionAndFilter()
    {
        Assert.Equal(
            "Phone disconnected",
            NotificationFeedPresenter.EmptyTitle(null, phoneConnected: false));
        Assert.Equal(
            "No notifications yet",
            NotificationFeedPresenter.EmptyTitle(null, phoneConnected: true));
        Assert.Equal(
            "No notifications from this app",
            NotificationFeedPresenter.EmptyTitle("net.whatsapp.WhatsApp", phoneConnected: true));
    }

    private static NotificationDto Item(
        uint uid,
        string appId,
        string appName,
        string title,
        DateTimeOffset at,
        string message = "") =>
        new()
        {
            Uid = uid,
            AppIdentifier = appId,
            AppDisplayName = appName,
            Title = title,
            Message = message,
            ReceivedAt = at
        };
}
