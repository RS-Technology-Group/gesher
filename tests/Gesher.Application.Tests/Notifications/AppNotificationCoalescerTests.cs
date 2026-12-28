using Gesher.Application.Notifications;

namespace Gesher.Application.Tests.Notifications;

public sealed class AppNotificationCoalescerTests
{
    [Fact]
    public void Plan_FirstNotification_HasNoReplace()
    {
        AppNotificationCoalescer coalescer = new();
        AppNotificationCoalescer.PublishPlan plan =
            coalescer.Plan("com.indeed.JobSearch", "Indeed", "Title", "Body");

        Assert.Equal(0u, plan.ReplacesId);
        Assert.Equal(1, plan.Count);
        Assert.Equal("Title", plan.Summary);
        Assert.Equal("Body", plan.Body);
    }

    [Fact]
    public void Plan_SecondSameApp_ReplacesAndCounts()
    {
        AppNotificationCoalescer coalescer = new();
        AppNotificationCoalescer.PublishPlan first =
            coalescer.Plan("com.indeed.JobSearch", "Indeed", "A", "one");
        coalescer.Remember(first.AppIdentifier, 42);

        AppNotificationCoalescer.PublishPlan second =
            coalescer.Plan("com.indeed.JobSearch", "Indeed", "B", "two");

        Assert.Equal(42u, second.ReplacesId);
        Assert.Equal(2, second.Count);
        Assert.Equal(("B (2 new)", "two"), (second.Summary, second.Body));
    }

    [Fact]
    public void Plan_DifferentApps_DoNotShareSlot()
    {
        AppNotificationCoalescer coalescer = new();
        AppNotificationCoalescer.PublishPlan indeed =
            coalescer.Plan("com.indeed.JobSearch", "Indeed", "A", "1");
        coalescer.Remember(indeed.AppIdentifier, 10);

        AppNotificationCoalescer.PublishPlan wa =
            coalescer.Plan("net.whatsapp.WhatsApp", "WhatsApp", "Ada", "hi");

        Assert.Equal(0u, wa.ReplacesId);
        Assert.Equal(1, wa.Count);
        Assert.Equal("Ada", wa.Summary);
    }

    [Fact]
    public void ForgetByNotificationId_ResetsSlot()
    {
        AppNotificationCoalescer coalescer = new();
        AppNotificationCoalescer.PublishPlan first =
            coalescer.Plan("com.indeed.JobSearch", "Indeed", "A", "1");
        coalescer.Remember(first.AppIdentifier, 7);
        coalescer.ForgetByNotificationId(7);

        AppNotificationCoalescer.PublishPlan again =
            coalescer.Plan("com.indeed.JobSearch", "Indeed", "B", "2");

        Assert.Equal(0u, again.ReplacesId);
        Assert.Equal(1, again.Count);
        Assert.Equal(("B", "2"), (again.Summary, again.Body));
    }

    [Fact]
    public void FormatLatest_HandlesEmptyParts()
    {
        Assert.Equal(("App", "hello"), AppNotificationCoalescer.FormatLatest(1, "App", "", "hello"));
        Assert.Equal(("Title", ""), AppNotificationCoalescer.FormatLatest(1, "App", "Title", "Title"));
        Assert.Equal(("Title (3 new)", "Body"), AppNotificationCoalescer.FormatLatest(3, "App", "Title", "Body"));
    }

    [Fact]
    public void Plan_WithoutPreview_HidesTitleAndMessage()
    {
        AppNotificationCoalescer coalescer = new();
        AppNotificationCoalescer.PublishPlan plan = coalescer.Plan("a", "App", "Ada", "secret", showPreview: false);
        Assert.Equal(("App", "New notification"), (plan.Summary, plan.Body));
        coalescer.Remember("a", 9);
        Assert.Equal("2 new notifications", coalescer.Plan("a", "App", "Ada", "secret", showPreview: false).Body);
        Assert.Equal(9u, coalescer.Forget("A"));
        Assert.Equal(0u, coalescer.Forget("A"));
    }
}
