using Gesher.Bluetooth.Ancs;

namespace Gesher.Daemon.IntegrationTests;

public sealed class AncsSubscriptionTests
{
    [Fact]
    public async Task AlreadyNotifyingStillRequiresBothSubscriptionsAndAcceptsImmediateReplay()
    {
        List<string> requests = [];
        bool receiving = false;
        await BluezAncsClient.SubscribeAsync("data", "events", path =>
        {
            requests.Add(path);
            Assert.Equal(path == "events", receiving);
            return Task.CompletedTask;
        }, _ => Task.FromResult(true), () => receiving = true, CancellationToken.None);

        Assert.Equal(new[] { "data", "events" }, requests);
    }

    [Fact]
    public async Task CancellationAfterDataSubscriptionDoesNotOpenEventChannel()
    {
        using CancellationTokenSource cts = new();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            BluezAncsClient.SubscribeAsync("data", "events", path =>
            {
                Assert.Equal("data", path);
                return Task.CompletedTask;
            }, _ =>
            {
                cts.Cancel();
                return Task.FromResult(true);
            }, () => Assert.Fail("Unexpected replay"), cts.Token));
    }
}
