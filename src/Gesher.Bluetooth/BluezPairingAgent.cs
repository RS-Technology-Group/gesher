using System.Text;
using Gesher.Bluetooth.DBus;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth;

public sealed class BluezPairingAgent : IPathMethodHandler, IAsyncDisposable
{
    public const string AgentPath = "/dev/gesher/Agent1";
    private const string AgentInterface = "org.bluez.Agent1";
    private const string AgentManagerInterface = "org.bluez.AgentManager1";
    private const string AgentManagerPath = "/org/bluez";
    private const string Capability = "KeyboardDisplay";

    private static readonly ReadOnlyMemory<byte> InterfaceXml = Encoding.UTF8.GetBytes(
        """
        <interface name="org.bluez.Agent1">
          <method name="Release"/>
          <method name="RequestPinCode">
            <arg direction="in" type="o" name="device"/>
            <arg direction="out" type="s" name="pincode"/>
          </method>
          <method name="DisplayPinCode">
            <arg direction="in" type="o" name="device"/>
            <arg direction="in" type="s" name="pincode"/>
          </method>
          <method name="RequestPasskey">
            <arg direction="in" type="o" name="device"/>
            <arg direction="out" type="u" name="passkey"/>
          </method>
          <method name="DisplayPasskey">
            <arg direction="in" type="o" name="device"/>
            <arg direction="in" type="u" name="passkey"/>
            <arg direction="in" type="q" name="entered"/>
          </method>
          <method name="RequestConfirmation">
            <arg direction="in" type="o" name="device"/>
            <arg direction="in" type="u" name="passkey"/>
          </method>
          <method name="RequestAuthorization">
            <arg direction="in" type="o" name="device"/>
          </method>
          <method name="AuthorizeService">
            <arg direction="in" type="o" name="device"/>
            <arg direction="in" type="s" name="uuid"/>
          </method>
          <method name="Cancel"/>
        </interface>
        """);

    private readonly BluezSystemConnection _system;
    private readonly object _gate = new();
    private bool _handlerAdded;
    private bool _registered;
    private bool _accepting;

    public BluezPairingAgent(BluezSystemConnection system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public string Path => AgentPath;

    public bool HandlesChildPaths => false;

    public async Task StartAcceptingAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _accepting = true;
        }

        EnsureHandler();
        if (_registered)
        {
            return;
        }

        await RegisterAsync();
        _registered = true;
    }

    public async Task StopAcceptingAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _accepting = false;
        }

        if (!_registered)
        {
            return;
        }

        try
        {
            await UnregisterAsync();
        }
        catch (DBusExceptionBase)
        {
        }

        _registered = false;
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.IsDBusIntrospectRequest)
        {
            context.ReplyIntrospectXml([InterfaceXml]);
            return ValueTask.CompletedTask;
        }

        Message request = context.Request;
        if (!string.Equals(request.InterfaceAsString, AgentInterface, StringComparison.Ordinal))
        {
            context.ReplyUnknownMethodError();
            return ValueTask.CompletedTask;
        }

        string? member = request.MemberAsString;
        bool accepting;
        lock (_gate)
        {
            accepting = _accepting;
        }

        switch (member)
        {
            case "Release":
            case "Cancel":
            case "DisplayPinCode":
            case "DisplayPasskey":
                ReplyEmpty(context);
                return ValueTask.CompletedTask;
            case "RequestConfirmation":
            case "RequestAuthorization":
            case "AuthorizeService":
                if (!accepting)
                {
                    context.ReplyError("org.bluez.Error.Rejected", "Enrollment window closed");
                    return ValueTask.CompletedTask;
                }

                ReplyEmpty(context);
                return ValueTask.CompletedTask;
            case "RequestPinCode":
                if (!accepting)
                {
                    context.ReplyError("org.bluez.Error.Rejected", "Enrollment window closed");
                    return ValueTask.CompletedTask;
                }

                {
                    using MessageWriter writer = context.CreateReplyWriter("s");
                    writer.WriteString("0000");
                    context.Reply(writer.CreateMessage());
                }

                return ValueTask.CompletedTask;
            case "RequestPasskey":
                if (!accepting)
                {
                    context.ReplyError("org.bluez.Error.Rejected", "Enrollment window closed");
                    return ValueTask.CompletedTask;
                }

                {
                    using MessageWriter writer = context.CreateReplyWriter("u");
                    writer.WriteUInt32(0);
                    context.Reply(writer.CreateMessage());
                }

                return ValueTask.CompletedTask;
            default:
                context.ReplyUnknownMethodError();
                return ValueTask.CompletedTask;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await StopAcceptingAsync(CancellationToken.None);
        }
        catch (DBusExceptionBase)
        {
        }
    }

    private static void ReplyEmpty(MethodContext context)
    {
        using MessageWriter writer = context.CreateReplyWriter(string.Empty);
        context.Reply(writer.CreateMessage());
    }

    private void EnsureHandler()
    {
        if (_handlerAdded)
        {
            return;
        }

        _system.Connection.AddMethodHandler(this);
        _handlerAdded = true;
    }

    private async Task RegisterAsync()
    {
        MessageBuffer register;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: AgentManagerPath,
                @interface: AgentManagerInterface,
                signature: "os",
                member: "RegisterAgent");
            writer.WriteObjectPath(AgentPath);
            writer.WriteString(Capability);
            register = writer.CreateMessage();
        }

        await _system.Connection.CallMethodAsync(register);

        MessageBuffer requestDefault;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: AgentManagerPath,
                @interface: AgentManagerInterface,
                signature: "o",
                member: "RequestDefaultAgent");
            writer.WriteObjectPath(AgentPath);
            requestDefault = writer.CreateMessage();
        }

        await _system.Connection.CallMethodAsync(requestDefault);
    }

    private Task UnregisterAsync()
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: AgentManagerPath,
                @interface: AgentManagerInterface,
                signature: "o",
                member: "UnregisterAgent");
            writer.WriteObjectPath(AgentPath);
            request = writer.CreateMessage();
        }

        return _system.Connection.CallMethodAsync(request);
    }
}
