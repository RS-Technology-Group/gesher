using System.Text;
using Gesher.Bluetooth.DBus;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth;

public sealed class BluezMapClientProfile : IPathMethodHandler, IAsyncDisposable
{
    public const string ProfilePath = "/dev/gesher/MapClient1";
    private const string ProfileInterface = "org.bluez.Profile1";
    private const string ProfileManagerInterface = "org.bluez.ProfileManager1";
    private const string ProfileManagerPath = "/org/bluez";
    public const string MessageAccessClientUuid = "00001134-0000-1000-8000-00805f9b34fb";

    private static readonly string ServiceRecord =
        """
        <?xml version="1.0" encoding="UTF-8" ?>
        <record>
          <attribute id="0x0001">
            <sequence>
              <uuid value="0x1134"/>
            </sequence>
          </attribute>
          <attribute id="0x0004">
            <sequence>
              <sequence>
                <uuid value="0x0100"/>
                <uint16 value="0x0011"/>
              </sequence>
              <sequence>
                <uuid value="0x0003"/>
                <uint8 value="0x01"/>
              </sequence>
              <sequence>
                <uuid value="0x0008"/>
              </sequence>
            </sequence>
          </attribute>
          <attribute id="0x0005">
            <sequence>
              <uuid value="0x1002"/>
            </sequence>
          </attribute>
          <attribute id="0x0009">
            <sequence>
              <sequence>
                <uuid value="0x1134"/>
                <uint16 value="0x0102"/>
              </sequence>
            </sequence>
          </attribute>
          <attribute id="0x0100">
            <text value="MAP Message Access Client" />
          </attribute>
        </record>
        """;

    private static readonly ReadOnlyMemory<byte> InterfaceXml = Encoding.UTF8.GetBytes(
        """
        <interface name="org.bluez.Profile1">
          <method name="Release"/>
          <method name="NewConnection">
            <arg direction="in" type="o" name="device"/>
            <arg direction="in" type="h" name="fd"/>
            <arg direction="in" type="a{sv}" name="properties"/>
          </method>
          <method name="RequestDisconnection">
            <arg direction="in" type="o" name="device"/>
          </method>
        </interface>
        """);

    private readonly BluezSystemConnection _system;
    private bool _handlerAdded;
    private bool _registered;

    public BluezMapClientProfile(BluezSystemConnection system)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
    }

    public string Path => ProfilePath;

    public bool HandlesChildPaths => false;

    public async Task EnsureRegisteredAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureHandler();
        if (_registered)
        {
            return;
        }

        await RegisterAsync();
        _registered = true;
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.IsDBusIntrospectRequest)
        {
            context.ReplyIntrospectXml([InterfaceXml]);
            return ValueTask.CompletedTask;
        }

        Message request = context.Request;
        if (!string.Equals(request.InterfaceAsString, ProfileInterface, StringComparison.Ordinal))
        {
            context.ReplyUnknownMethodError();
            return ValueTask.CompletedTask;
        }

        string? member = request.MemberAsString;
        if (member is "Release" or "NewConnection" or "RequestDisconnection")
        {
            using MessageWriter writer = context.CreateReplyWriter(string.Empty);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }

        context.ReplyUnknownMethodError();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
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
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: ProfileManagerPath,
                @interface: ProfileManagerInterface,
                signature: "osa{sv}",
                member: "RegisterProfile");
            writer.WriteObjectPath(ProfilePath);
            writer.WriteString(MessageAccessClientUuid);
            writer.WriteDictionary(new Dictionary<string, VariantValue>(StringComparer.Ordinal)
            {
                ["Name"] = VariantValue.String("Message Access"),
                ["Role"] = VariantValue.String("client"),
                ["ServiceRecord"] = VariantValue.String(ServiceRecord)
            });
            request = writer.CreateMessage();
        }

        await _system.Connection.CallMethodAsync(request);
    }

    private Task UnregisterAsync()
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _system.Connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: ProfileManagerPath,
                @interface: ProfileManagerInterface,
                signature: "o",
                member: "UnregisterProfile");
            writer.WriteObjectPath(ProfilePath);
            request = writer.CreateMessage();
        }

        return _system.Connection.CallMethodAsync(request);
    }
}
