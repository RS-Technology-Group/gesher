using Gesher.Application.Notifications;
using Gesher.Core.Notifications;

namespace Gesher.Application.Tests.Notifications;

public sealed class AncsNotificationServiceTests
{
    [Fact]
    public void TryAdd_RaisesOnlyWhenContentChanges()
    {
        AncsNotificationService service = new(new NotificationInbox(), new AppCatalog());
        int added = 0;
        service.NotificationAdded += _ => added++;
        AncsNotification Create(string message, bool preExisting) => new(
            7, AncsCategories.Social, "test.app", "Ada", message, DateTimeOffset.UtcNow, preExisting);

        Assert.True(service.TryAdd(Create("one", false)));
        Assert.True(service.TryAdd(Create("one", true)));
        Assert.Equal(1, added);
        Assert.True(service.TryAdd(Create("two", false)));
        Assert.Equal(2, added);
        Assert.Equal(1, service.Inbox.Count);
    }

    [Fact]
    public void TryAdd_RaisesNotificationAdded()
    {
        AncsNotificationService service = new(new NotificationInbox(), new AppCatalog());
        AncsNotification? seen = null;
        service.NotificationAdded += n => seen = n;

        AncsNotification notification = new(
            7,
            AncsCategories.Social,
            "com.apple.MobileSMS",
            "Ada",
            "hi",
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"));

        Assert.True(service.TryAdd(notification));
        Assert.Same(notification, seen);
        Assert.Equal(1, service.Inbox.Count);
    }

    [Fact]
    public void TryAdd_BlockedApp_IsRejected()
    {
        AppCatalog apps = new();
        apps.ReplaceBlocked(["com.blocked.app"]);
        AncsNotificationService service = new(new NotificationInbox(), apps);
        int added = 0;
        service.NotificationAdded += _ => added++;

        Assert.False(service.TryAdd(new AncsNotification(
            8,
            AncsCategories.Other,
            "com.blocked.app",
            "x",
            "y",
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"))));
        Assert.Equal(0, added);
        Assert.Equal(0, service.Inbox.Count);
    }

    [Fact]
    public void Remove_RaisesChanged()
    {
        AncsNotificationService service = new(new NotificationInbox(), new AppCatalog());
        Assert.True(service.TryAdd(new AncsNotification(
            9,
            AncsCategories.Social,
            "com.apple.MobileSMS",
            "Ada",
            "hi",
            DateTimeOffset.Parse("2026-10-23T12:00:00Z"))));
        int changes = 0;
        service.Changed += () => changes++;

        service.Remove(9);

        Assert.Equal(1, changes);
        Assert.Equal(0, service.Inbox.Count);
    }
}
