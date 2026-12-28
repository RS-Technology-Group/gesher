using Gesher.Application.Persistence;
using Gesher.Application.Ports;
using Gesher.Application.Session;
using Gesher.Core.Devices;
using Gesher.TestSupport;

namespace Gesher.Application.Tests.Session;

public sealed class AutoReconnectorTests
{
    private readonly ExclusivePhoneRegistry _registry = new();
    private readonly PhoneSessionState _session = new();
    private readonly NullBondManager _bonds = new();
    private readonly MemoryStore _store = new();
    private readonly FakeClock _clock = new(DateTimeOffset.Parse("2026-12-27T12:00:00Z"));
    private readonly AutoReconnector _reconnector;

    public AutoReconnectorTests()
    {
        Assert.True(_registry.TryRegister(DeviceId.FromBondKey("synthetic"), "iPhone"));
        _reconnector = new AutoReconnector(_registry, _session, _bonds, _store, _clock);
    }

    [Fact]
    public async Task Tick_RetriesWithGrowingIntervals()
    {
        int expected = 0;
        foreach (TimeSpan delay in AutoReconnector.Delays.Append(AutoReconnector.Delays[^1]))
        {
            _reconnector.Tick();
            _clock.Advance(delay - TimeSpan.FromSeconds(1));
            _reconnector.Tick();
            await Task.Delay(20);
            Assert.Equal(expected, _bonds.ConnectCount);

            _clock.Advance(TimeSpan.FromSeconds(1));
            _reconnector.Tick();
            expected++;
            await WaitForAsync(() => _bonds.ConnectCount == expected);
            await Task.Delay(20);
        }
    }

    [Fact]
    public async Task Tick_DoesNotOverlapAttempts()
    {
        await StartPendingAttemptAsync();

        _clock.Advance(TimeSpan.FromHours(1));
        _reconnector.Tick();
        _clock.Advance(TimeSpan.FromHours(1));
        _reconnector.Tick();
        await Task.Delay(20);

        Assert.Equal(1, _bonds.ConnectCount);
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("paused")]
    [InlineData("suspended")]
    [InlineData("forgotten")]
    [InlineData("connected")]
    public async Task PendingAttempt_IsCancelledAndNotRepeated(string reason)
    {
        await StartPendingAttemptAsync();

        switch (reason)
        {
            case "disabled":
                await _reconnector.SetEnabledAsync(false, CancellationToken.None);
                break;
            case "paused":
                await _reconnector.SetPausedAsync(true);
                break;
            case "suspended":
                _session.SuspendByUser();
                break;
            case "forgotten":
                _registry.Forget();
                break;
            default:
                _session.SetConnected(true);
                break;
        }

        _reconnector.Tick();
        await WaitForAsync(() => _bonds.ConnectCancelled);
        _clock.Advance(TimeSpan.FromHours(1));
        _reconnector.Tick();
        _clock.Advance(TimeSpan.FromHours(1));
        _reconnector.Tick();
        await Task.Delay(20);

        Assert.Equal(1, _bonds.ConnectCount);
    }

    [Fact]
    public async Task Resume_AfterQuit_TriesAgain()
    {
        await _reconnector.SetPausedAsync(true);
        _reconnector.Tick();
        await _reconnector.SetPausedAsync(false);

        _reconnector.Tick();
        _clock.Advance(AutoReconnector.Delays[0]);
        _reconnector.Tick();

        await WaitForAsync(() => _bonds.ConnectCount == 1);
    }

    [Fact]
    public async Task Preference_IsSavedAndDefaultsToOn()
    {
        string directory = Directory.CreateTempSubdirectory("gesher-reconnect-").FullName;
        try
        {
            string path = Path.Combine(directory, "auto-reconnect.json");
            AutoReconnector first = new(_registry, _session, _bonds, new FileReconnectPreferenceStore(path), _clock);
            await first.LoadAsync(CancellationToken.None);
            Assert.True(first.Enabled);
            await first.SetEnabledAsync(false, CancellationToken.None);

            AutoReconnector second = new(_registry, _session, _bonds, new FileReconnectPreferenceStore(path), _clock);
            await second.LoadAsync(CancellationToken.None);
            Assert.False(second.Enabled);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private async Task StartPendingAttemptAsync()
    {
        _bonds.PendingConnect = new TaskCompletionSource();
        _reconnector.Tick();
        _clock.Advance(AutoReconnector.Delays[0]);
        _reconnector.Tick();
        await WaitForAsync(() => _bonds.ConnectCount == 1);
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "Condition not reached.");
            await Task.Delay(5);
        }
    }

    private sealed class MemoryStore : IReconnectPreferenceStore
    {
        public bool Enabled { get; set; } = true;

        public Task<bool> LoadEnabledAsync(CancellationToken cancellationToken) => Task.FromResult(Enabled);

        public Task SaveEnabledAsync(bool enabled, CancellationToken cancellationToken)
        {
            Enabled = enabled;
            return Task.CompletedTask;
        }
    }
}
