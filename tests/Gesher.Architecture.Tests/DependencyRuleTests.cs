using System.Reflection;
using Gesher.App.Presentation;
using Gesher.Application.Ports;
using Gesher.Bluetooth;
using Gesher.Contracts.V1;
using Gesher.Core.Devices;

namespace Gesher.Architecture.Tests;

public sealed class DependencyRuleTests
{
    [Fact]
    public void Core_DoesNotReference_OuterLayers()
    {
        Assembly core = typeof(DeviceId).Assembly;
        string[] forbidden =
        [
            "Gesher.Application",
            "Gesher.Bluetooth",
            "Gesher.Contracts",
            "Gesher.Daemon",
            "Tmds.DBus",
            "Tmds.DBus.Protocol"
        ];

        Assert.DoesNotContain(
            core.GetReferencedAssemblies().Select(name => name.Name),
            name => forbidden.Contains(name, StringComparer.Ordinal));
    }

    [Fact]
    public void Contracts_DoesNotReference_DomainOrAdapters()
    {
        Assembly contracts = typeof(SessionStateDto).Assembly;
        string[] forbidden =
        [
            "Gesher.Core",
            "Gesher.Application",
            "Gesher.Bluetooth",
            "Gesher.Daemon"
        ];

        Assert.DoesNotContain(
            contracts.GetReferencedAssemblies().Select(name => name.Name),
            name => forbidden.Contains(name, StringComparer.Ordinal));
    }

    [Fact]
    public void Application_OnlyReferences_Core_AmongGesherProjects()
    {
        Assembly application = typeof(IClock).Assembly;
        HashSet<string> gesherRefs = application.GetReferencedAssemblies()
            .Select(name => name.Name!)
            .Where(name => name.StartsWith("Gesher.", StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(new HashSet<string>(StringComparer.Ordinal) { "Gesher.Core" }, gesherRefs);
    }

    [Fact]
    public void Bluetooth_DoesNotReference_DaemonOrContracts()
    {
        Assembly bluetooth = typeof(BluezAdapterNaming).Assembly;
        string[] forbidden = ["Gesher.Daemon", "Gesher.Contracts"];

        Assert.DoesNotContain(
            bluetooth.GetReferencedAssemblies().Select(name => name.Name),
            name => forbidden.Contains(name, StringComparer.Ordinal));
    }

    [Fact]
    public void App_OnlyReferences_Contracts_AmongGesherProjects()
    {
        Assembly app = typeof(SessionStatusPresenter).Assembly;
        HashSet<string> gesherRefs = app.GetReferencedAssemblies()
            .Select(name => name.Name!)
            .Where(name => name.StartsWith("Gesher.", StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(new HashSet<string>(StringComparer.Ordinal) { "Gesher.Contracts" }, gesherRefs);
    }
}
