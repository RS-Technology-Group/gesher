using System.Text;
using Tmds.DBus.Protocol;

namespace Gesher.App.Tray;

/// <summary>Serves the flat tray menu over com.canonical.dbusmenu.</summary>
public sealed class DBusMenu : IPathMethodHandler
{
    public const string ObjectPath = "/MenuBar";
    private const string MenuInterface = "com.canonical.dbusmenu";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    private static readonly ReadOnlyMemory<byte> IntrospectionXml = Encoding.UTF8.GetBytes(
        """
        <interface name="com.canonical.dbusmenu">
          <property name="Version" type="u" access="read"/>
          <property name="TextDirection" type="s" access="read"/>
          <property name="Status" type="s" access="read"/>
          <property name="IconThemePath" type="as" access="read"/>
          <method name="GetLayout"><arg type="i" direction="in"/><arg type="i" direction="in"/><arg type="as" direction="in"/><arg type="u" direction="out"/><arg type="(ia{sv}av)" direction="out"/></method>
          <method name="GetGroupProperties"><arg type="ai" direction="in"/><arg type="as" direction="in"/><arg type="a(ia{sv})" direction="out"/></method>
          <method name="GetProperty"><arg type="i" direction="in"/><arg type="s" direction="in"/><arg type="v" direction="out"/></method>
          <method name="Event"><arg type="i" direction="in"/><arg type="s" direction="in"/><arg type="v" direction="in"/><arg type="u" direction="in"/></method>
          <method name="EventGroup"><arg type="a(isvu)" direction="in"/><arg type="ai" direction="out"/></method>
          <method name="AboutToShow"><arg type="i" direction="in"/><arg type="b" direction="out"/></method>
          <method name="AboutToShowGroup"><arg type="ai" direction="in"/><arg type="ai" direction="out"/><arg type="ai" direction="out"/></method>
          <signal name="ItemsPropertiesUpdated"><arg type="a(ia{sv})"/><arg type="a(ias)"/></signal>
          <signal name="LayoutUpdated"><arg type="u"/><arg type="i"/></signal>
        </interface>
        """);

    private readonly DBusConnection _connection;
    private readonly object _gate = new();
    private IReadOnlyList<TrayMenuItem> _items;
    private uint _revision = 1;

    public DBusMenu(DBusConnection connection, IReadOnlyList<TrayMenuItem> items)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _items = items ?? throw new ArgumentNullException(nameof(items));
    }

    public event Action<TrayCommand>? CommandRequested;

    public string Path => ObjectPath;

    public bool HandlesChildPaths => false;

    /// <summary>Returns false when nothing changed, so that hosts do not redraw.</summary>
    public bool Update(IReadOnlyList<TrayMenuItem> items)
    {
        lock (_gate)
        {
            if (_items.SequenceEqual(items))
            {
                return false;
            }

            _items = items;
            _revision++;
            return true;
        }
    }

    public void EmitLayoutUpdated()
    {
        using MessageWriter writer = _connection.GetMessageWriter();
        writer.WriteSignalHeader(
            destination: null, path: ObjectPath, @interface: MenuInterface, member: "LayoutUpdated", signature: "ui");
        lock (_gate)
        {
            writer.WriteUInt32(_revision);
        }

        writer.WriteInt32(0);
        _ = _connection.TrySendMessage(writer.CreateMessage());
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.IsDBusIntrospectRequest)
        {
            context.ReplyIntrospectXml([IntrospectionXml]);
            return ValueTask.CompletedTask;
        }

        Message request = context.Request;
        string signature = request.SignatureAsString ?? string.Empty;
        switch (request.InterfaceAsString, request.MemberAsString, signature)
        {
            case (MenuInterface, "GetLayout", "iias"):
                ReplyLayout(context);
                break;
            case (MenuInterface, "GetGroupProperties", "aias"):
                ReplyGroupProperties(context);
                break;
            case (MenuInterface, "GetProperty", "is"):
                ReplyProperty(context);
                break;
            case (MenuInterface, "Event", "isvu"):
            {
                Reader reader = request.GetBodyReader();
                int id = reader.ReadInt32();
                HandleEvent(id, reader.ReadString());
                using MessageWriter writer = context.CreateReplyWriter(string.Empty);
                context.Reply(writer.CreateMessage());
                break;
            }
            case (MenuInterface, "EventGroup", "a(isvu)"):
                ReplyEventGroup(context);
                break;
            case (MenuInterface, "AboutToShow", "i"):
            {
                using MessageWriter writer = context.CreateReplyWriter("b");
                writer.WriteBool(false);
                context.Reply(writer.CreateMessage());
                break;
            }
            case (MenuInterface, "AboutToShowGroup", "ai"):
            {
                using MessageWriter writer = context.CreateReplyWriter("aiai");
                writer.WriteArray(Array.Empty<int>());
                writer.WriteArray(Array.Empty<int>());
                context.Reply(writer.CreateMessage());
                break;
            }
            case (PropertiesInterface, "Get", "ss"):
            {
                Reader reader = request.GetBodyReader();
                _ = reader.ReadString();
                if (!MenuProperties().TryGetValue(reader.ReadString(), out VariantValue value))
                {
                    context.ReplyError("org.freedesktop.DBus.Error.UnknownProperty", "Unknown property.");
                    break;
                }

                using MessageWriter writer = context.CreateReplyWriter("v");
                writer.WriteVariant(value);
                context.Reply(writer.CreateMessage());
                break;
            }
            case (PropertiesInterface, "GetAll", "s"):
            {
                using MessageWriter writer = context.CreateReplyWriter("a{sv}");
                writer.WriteDictionary(MenuProperties());
                context.Reply(writer.CreateMessage());
                break;
            }
            default:
                context.ReplyUnknownMethodError();
                break;
        }

        return ValueTask.CompletedTask;
    }

    private static Dictionary<string, VariantValue> MenuProperties() => new(StringComparer.Ordinal)
    {
        ["Version"] = VariantValue.UInt32(3),
        ["TextDirection"] = VariantValue.String("ltr"),
        ["Status"] = VariantValue.String("normal"),
        ["IconThemePath"] = VariantValue.Array(Array.Empty<string>())
    };

    private static Dictionary<string, VariantValue> ItemProperties(TrayMenuItem item) =>
        item.IsSeparator
            ? new(StringComparer.Ordinal) { ["type"] = VariantValue.String("separator") }
            : new(StringComparer.Ordinal)
            {
                // An underscore marks a mnemonic, so a literal one is doubled.
                ["label"] = VariantValue.String(item.Label.Replace("_", "__", StringComparison.Ordinal)),
                ["enabled"] = VariantValue.Bool(item.Enabled),
                ["visible"] = VariantValue.Bool(true)
            };

    private static Dictionary<string, VariantValue> RootProperties() =>
        new(StringComparer.Ordinal) { ["children-display"] = VariantValue.String("submenu") };

    private (uint Revision, IReadOnlyList<TrayMenuItem> Items) Snapshot()
    {
        lock (_gate)
        {
            return (_revision, _items);
        }
    }

    private void ReplyLayout(MethodContext context)
    {
        Reader reader = context.Request.GetBodyReader();
        int parent = reader.ReadInt32();
        int depth = reader.ReadInt32();
        (uint revision, IReadOnlyList<TrayMenuItem> items) = Snapshot();
        TrayMenuItem? single = items.FirstOrDefault(item => item.Id == parent);
        if (parent != 0 && single is null)
        {
            context.ReplyError("org.freedesktop.DBus.Error.InvalidArgs", "Unknown menu item.");
            return;
        }

        using MessageWriter writer = context.CreateReplyWriter("u(ia{sv}av)");
        writer.WriteUInt32(revision);
        writer.WriteStructureStart();
        writer.WriteInt32(parent);
        writer.WriteDictionary(single is null ? RootProperties() : ItemProperties(single));
        ArrayStart children = writer.WriteArrayStart(DBusType.Variant);
        if (single is null && depth != 0)
        {
            foreach (TrayMenuItem item in items)
            {
                writer.WriteVariant(Struct.Create(
                    item.Id,
                    new Dict<string, VariantValue>(ItemProperties(item)),
                    new Array<VariantValue>()));
            }
        }

        writer.WriteArrayEnd(children);
        context.Reply(writer.CreateMessage());
    }

    private void ReplyGroupProperties(MethodContext context)
    {
        int[] ids = context.Request.GetBodyReader().ReadArrayOfInt32();
        using MessageWriter writer = context.CreateReplyWriter("a(ia{sv})");
        ArrayStart array = writer.WriteArrayStart(DBusType.Struct);
        if (ids.Length == 0 || ids.Contains(0))
        {
            writer.WriteStructureStart();
            writer.WriteInt32(0);
            writer.WriteDictionary(RootProperties());
        }

        foreach (TrayMenuItem item in Snapshot().Items.Where(item => ids.Length == 0 || ids.Contains(item.Id)))
        {
            writer.WriteStructureStart();
            writer.WriteInt32(item.Id);
            writer.WriteDictionary(ItemProperties(item));
        }

        writer.WriteArrayEnd(array);
        context.Reply(writer.CreateMessage());
    }

    private void ReplyProperty(MethodContext context)
    {
        Reader reader = context.Request.GetBodyReader();
        int id = reader.ReadInt32();
        string name = reader.ReadString();
        TrayMenuItem? item = Snapshot().Items.FirstOrDefault(item => item.Id == id);
        if (item is null || !ItemProperties(item).TryGetValue(name, out VariantValue value))
        {
            context.ReplyError("org.freedesktop.DBus.Error.InvalidArgs", "Unknown menu property.");
            return;
        }

        using MessageWriter writer = context.CreateReplyWriter("v");
        writer.WriteVariant(value);
        context.Reply(writer.CreateMessage());
    }

    private void ReplyEventGroup(MethodContext context)
    {
        Reader reader = context.Request.GetBodyReader();
        ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            int id = reader.ReadInt32();
            string kind = reader.ReadString();
            _ = reader.ReadVariantValue();
            _ = reader.ReadUInt32();
            HandleEvent(id, kind);
        }

        using MessageWriter writer = context.CreateReplyWriter("ai");
        writer.WriteArray(Array.Empty<int>());
        context.Reply(writer.CreateMessage());
    }

    private void HandleEvent(int id, string kind)
    {
        TrayMenuItem? item = Snapshot().Items.FirstOrDefault(item => item.Id == id);
        if (kind == "clicked" && item is { Enabled: true, Command: not TrayCommand.None })
        {
            CommandRequested?.Invoke(item.Command);
        }
    }
}
