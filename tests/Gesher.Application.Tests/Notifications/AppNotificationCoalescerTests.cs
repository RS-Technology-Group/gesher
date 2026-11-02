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
        Assert.Equal("Indeed", plan.Summary);
        Assert.Equal("Title\nBody", plan.Body);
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
        Assert.Equal("2 new\nB\ntwo", second.Body);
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
        Assert.Equal("WhatsApp", wa.Summary);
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
        Assert.Equal("B\n2", again.Body);
    }

    [Fact]
    public void FormatBody_HandlesEmptyParts()
    {
        Assert.Equal("hello", AppNotificationCoalescer.FormatBody(1, "", "hello"));
        Assert.Equal("Title", AppNotificationCoalescer.FormatBody(1, "Title", ""));
        Assert.Equal("3 new\nTitle\nBody", AppNotificationCoalescer.FormatBody(3, "Title", "Body"));
    }
}
