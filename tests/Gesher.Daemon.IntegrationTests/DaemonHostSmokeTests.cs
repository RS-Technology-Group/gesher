using Gesher.Application.Ports;
using Gesher.Daemon.Pairing;

namespace Gesher.Daemon.IntegrationTests;

public sealed class DaemonHostSmokeTests
{
    [Fact]
    public void PostPairWarmup_DoesNotReceiveAnSmsClient()
    {
        var dependencies = typeof(PostPairWarmup).GetConstructors()
            .SelectMany(constructor => constructor.GetParameters());

        Assert.DoesNotContain(dependencies, parameter =>
            typeof(IMessageClient).IsAssignableFrom(parameter.ParameterType));
    }

    [Fact]
    public void DaemonAssembly_Loads()
    {
        Type? worker = Type.GetType("Gesher.Daemon.Worker, Gesher.Daemon");
        Assert.NotNull(worker);
    }
}
