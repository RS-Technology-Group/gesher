using System.Text;
using Gesher.App.Localization;
using Gesher.Contracts.V1;
using Tmds.DBus.Protocol;

namespace Gesher.App.Tray;

public sealed class StatusNotifierTray : IPathMethodHandler, IAsyncDisposable
{
    private const string ItemInterface = "org.kde.StatusNotifierItem";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    private const string WatcherService = "org.kde.StatusNotifierWatcher";
    private const string WatcherPath = "/StatusNotifierWatcher";
    private const string WatcherInterface = "org.kde.StatusNotifierWatcher";

    private static readonly ObjectPath ItemObjectPath = new("/StatusNotifierItem");

    private static readonly ReadOnlyMemory<byte> IntrospectionXml = Encoding.UTF8.GetBytes(
        """
        <node>
          <interface name="org.kde.StatusNotifierItem">
            <method name="ContextMenu"><arg type="i" direction="in"/><arg type="i" direction="in"/></method>
            <method name="Activate"><arg type="i" direction="in"/><arg type="i" direction="in"/></method>
            <method name="SecondaryActivate"><arg type="i" direction="in"/><arg type="i" direction="in"/></method>
            <method name="Scroll"><arg type="i" direction="in"/><arg type="s" direction="in"/></method>
            <property name="Category" type="s" access="read"/>
            <property name="Id" type="s" access="read"/>
            <property name="Title" type="s" access="read"/>
            <property name="Status" type="s" access="read"/>
            <property name="WindowId" type="i" access="read"/>
            <property name="IconName" type="s" access="read"/>
            <property name="IconThemePath" type="s" access="read"/>
            <property name="Menu" type="o" access="read"/>
            <property name="ItemIsMenu" type="b" access="read"/>
            <signal name="NewTitle"/><signal name="NewIcon"/>
            <signal name="NewStatus"><arg type="s"/></signal>
          </interface>
        </node>
        """);

    private readonly DBusConnection _connection;
    private readonly DBusMenu _menu;
    // Ubuntu/GNOME AppIndicator hosts list freedesktop well-known names; org.kde.* often never shows.
    private readonly string _serviceName =
        $"org.freedesktop.StatusNotifierItem-{Environment.ProcessId}-1";

    private readonly object _gate = new();
    private IDisposable? _watcherSubscription;
    private string _title;
    private bool _started;
    private volatile bool _available;

    public StatusNotifierTray()
        : this(DBusAddress.Session!)
    {
    }

    public StatusNotifierTray(string address)
    {
        _connection = new DBusConnection(address);
        _title = TitleFor(null);
        _menu = new DBusMenu(_connection, TrayMenu.Build(null));
        _menu.CommandRequested += command => CommandRequested?.Invoke(command);
    }

    /// <summary>Raised on a D-Bus thread.</summary>
    public event Action<TrayCommand>? CommandRequested;

    /// <summary>True while a tray host shows the icon.</summary>
    public bool IsAvailable => _available;

    public string Path => ItemObjectPath;

    public bool HandlesChildPaths => false;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_started)
        {
            return;
        }

        await _connection.ConnectAsync();
        _connection.AddMethodHandler(this);
        _connection.AddMethodHandler(_menu);
        await _connection.RequestNameAsync(_serviceName);
        _started = true;

        // At login the app can start before the tray host, and the host can restart later.
        _watcherSubscription = await _connection.AddMatchAsync(
            new MatchRule
            {
                Type = MessageType.Signal,
                Sender = "org.freedesktop.DBus",
                Interface = "org.freedesktop.DBus",
                Member = "NameOwnerChanged",
                Arg0 = WatcherService
            },
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                _ = reader.ReadString();
                _ = reader.ReadString();
                return reader.ReadString();
            },
            owner =>
            {
                if (owner.HasValue)
                {
                    _available = false;
                    if (owner.Value.Length > 0)
                    {
                        _ = TryRegisterAsync();
                    }
                }
            },
            false,
            ObserverFlags.None,
            null);
        await TryRegisterAsync();
    }

    public void UpdateState(SessionStateDto state)
    {
        ArgumentNullException.ThrowIfNull(state);
        string title = TitleFor(state);
        bool titleChanged;
        lock (_gate)
        {
            titleChanged = _title != title;
            _title = title;
        }

        // State signals arrive often. Repeating unchanged values makes some hosts redraw the icon.
        bool menuChanged = _menu.Update(TrayMenu.Build(state));
        if (_started && titleChanged)
        {
            EmitSignal("NewTitle");
        }

        if (_started && menuChanged)
        {
            _menu.EmitLayoutUpdated();
        }
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.IsDBusIntrospectRequest)
        {
            context.ReplyIntrospectXml([IntrospectionXml]);
            return ValueTask.CompletedTask;
        }

        Message request = context.Request;
        string? iface = request.InterfaceAsString;
        string? member = request.MemberAsString;

        if (string.Equals(iface, PropertiesInterface, StringComparison.Ordinal))
        {
            return HandlePropertiesAsync(context, member);
        }

        if (string.Equals(iface, ItemInterface, StringComparison.Ordinal))
        {
            return HandleItemMethodAsync(context, member);
        }

        context.ReplyUnknownMethodError();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _available = false;
        _watcherSubscription?.Dispose();
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private ValueTask HandleItemMethodAsync(MethodContext context, string? member)
    {
        switch (member)
        {
            case "Activate":
            case "SecondaryActivate":
                CommandRequested?.Invoke(TrayCommand.Open);
                ReplyEmpty(context);
                return ValueTask.CompletedTask;
            case "ContextMenu": // Hosts draw the exported menu.
            case "Scroll":
                ReplyEmpty(context);
                return ValueTask.CompletedTask;
            default:
                context.ReplyUnknownMethodError();
                return ValueTask.CompletedTask;
        }
    }

    private ValueTask HandlePropertiesAsync(MethodContext context, string? member)
    {
        if (member == "Get")
        {
            Reader reader = context.Request.GetBodyReader();
            _ = reader.ReadString();
            string property = reader.ReadString();
            using MessageWriter writer = context.CreateReplyWriter("v");
            writer.WriteVariant(GetProperty(property));
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }

        if (member == "GetAll")
        {
            using MessageWriter writer = context.CreateReplyWriter("a{sv}");
            writer.WriteDictionary(AllProperties());
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }

        context.ReplyUnknownMethodError();
        return ValueTask.CompletedTask;
    }

    private Dictionary<string, VariantValue> AllProperties()
    {
        string title;
        lock (_gate)
        {
            title = _title;
        }

        return new Dictionary<string, VariantValue>(StringComparer.Ordinal)
        {
            ["Category"] = VariantValue.String("Communications"),
            ["Id"] = VariantValue.String("gesher"),
            ["Title"] = VariantValue.String(title),
            ["Status"] = VariantValue.String("Active"),
            ["WindowId"] = VariantValue.Int32(0),
            ["IconName"] = VariantValue.String("gesher-symbolic"),
            // The package installs the icon in the default theme path. A custom path here hides it.
            ["IconThemePath"] = VariantValue.String(string.Empty),
            ["Menu"] = VariantValue.ObjectPath(new ObjectPath(DBusMenu.ObjectPath)),
            ["ItemIsMenu"] = VariantValue.Bool(false)
        };
    }

    private VariantValue GetProperty(string property)
    {
        Dictionary<string, VariantValue> all = AllProperties();
        return all.TryGetValue(property, out VariantValue value)
            ? value
            : VariantValue.String(string.Empty);
    }

    private static string TitleFor(SessionStateDto? state) =>
        $"{UiText.T("app.name")}: {TrayMenu.StatusLabel(state)}";

    private async Task TryRegisterAsync()
    {
        try
        {
            await RegisterWithWatcherAsync();
            _available = true;
        }
        catch (Exception)
        {
            _available = false;
        }
    }

    private async Task RegisterWithWatcherAsync()
    {
        // The Ubuntu extension also accepts "name@path" and "namepath", but then keeps them as an
        // invalid bus name, without an icon or a menu. Use only the two forms every host supports.
        string[] candidates = [_serviceName, ItemObjectPath.ToString()];
        Exception? lastError = null;
        foreach (string service in candidates)
        {
            try
            {
                await CallRegisterAsync(service);
                return;
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }

        if (lastError is not null)
        {
            throw lastError;
        }
    }

    private async Task CallRegisterAsync(string service)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = _connection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: WatcherService,
                path: WatcherPath,
                @interface: WatcherInterface,
                signature: "s",
                member: "RegisterStatusNotifierItem");
            writer.WriteString(service);
            request = writer.CreateMessage();
        }

        await _connection.CallMethodAsync(request);
    }

    private void EmitSignal(string member)
    {
        using MessageWriter writer = _connection.GetMessageWriter();
        writer.WriteSignalHeader(
            destination: null,
            path: ItemObjectPath,
            @interface: ItemInterface,
            member: member);
        _ = _connection.TrySendMessage(writer.CreateMessage());
    }

    private static void ReplyEmpty(MethodContext context)
    {
        using MessageWriter writer = context.CreateReplyWriter(string.Empty);
        context.Reply(writer.CreateMessage());
    }
}
