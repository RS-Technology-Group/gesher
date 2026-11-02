using System.Text;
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

    private readonly DBusConnection _connection = new(DBusAddress.Session!);
    // Ubuntu/GNOME AppIndicator hosts list freedesktop well-known names; org.kde.* often never shows.
    private readonly string _serviceName =
        $"org.freedesktop.StatusNotifierItem-{Environment.ProcessId}-1";

    private readonly object _gate = new();
    private string _title = "Gesher";
    private bool _started;

    public event Action? OpenRequested;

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
        await _connection.RequestNameAsync(_serviceName);
        await RegisterWithWatcherAsync();
        _started = true;
        EmitSignal("NewIcon");
        EmitSignal("NewTitle");
        EmitNewStatus();
    }

    public void UpdateStatus(string title, string tooltip)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        _ = tooltip;
        lock (_gate)
        {
            _title = title;
        }

        if (_started)
        {
            EmitSignal("NewTitle");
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
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private ValueTask HandleItemMethodAsync(MethodContext context, string? member)
    {
        switch (member)
        {
            case "Activate":
            case "SecondaryActivate":
            case "ContextMenu":
                OpenRequested?.Invoke();
                ReplyEmpty(context);
                return ValueTask.CompletedTask;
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
            ["IconName"] = VariantValue.String("gesher"),
            ["IconThemePath"] = VariantValue.String("/usr/share/icons/hicolor"),
            ["Menu"] = VariantValue.ObjectPath(new ObjectPath("/")),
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

    private async Task RegisterWithWatcherAsync()
    {
        string? unique = _connection.UniqueName;
        List<string> candidates = [];
        if (!string.IsNullOrWhiteSpace(unique))
        {
            // Ayatana/Ubuntu style: :1.42@/StatusNotifierItem
            candidates.Add($"{unique}@{ItemObjectPath}");
        }

        // Electron/Claude style (works on this host for claude-desktop)
        candidates.Add(_serviceName);

        if (!string.IsNullOrWhiteSpace(unique))
        {
            candidates.Add($"{unique}{ItemObjectPath}");
        }

        candidates.Add(ItemObjectPath.ToString());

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

    private void EmitNewStatus()
    {
        using MessageWriter writer = _connection.GetMessageWriter();
        writer.WriteSignalHeader(
            destination: null,
            path: ItemObjectPath,
            @interface: ItemInterface,
            signature: "s",
            member: "NewStatus");
        writer.WriteString("Active");
        _ = _connection.TrySendMessage(writer.CreateMessage());
    }

    private static void ReplyEmpty(MethodContext context)
    {
        using MessageWriter writer = context.CreateReplyWriter(string.Empty);
        context.Reply(writer.CreateMessage());
    }
}
