namespace Gesher.Daemon.IntegrationTests;

public sealed class DaemonHostSmokeTests
{
    [Fact]
    public void DaemonAssembly_Loads()
    {
        Type? worker = Type.GetType("Gesher.Daemon.Worker, Gesher.Daemon");
        Assert.NotNull(worker);
    }
}
