using Tmds.DBus.Protocol;

string mode = args.Length > 0 ? args[0] : "get-alias";
string adapterPath = args.Length > 1 ? args[1] : "/org/bluez/hci0";

using var connection = new DBusConnection(DBusAddress.System!);
await connection.ConnectAsync();

if (mode == "get-alias")
{
    string alias = await GetStringPropertyAsync(connection, adapterPath, "org.bluez.Adapter1", "Alias");
    Console.WriteLine($"ALIAS {alias}");
    return;
}

if (mode == "set-alias")
{
    string value = args.Length > 2 ? args[2] : "Gesher-TEST";
    await SetStringPropertyAsync(connection, adapterPath, "org.bluez.Adapter1", "Alias", value);
    string alias = await GetStringPropertyAsync(connection, adapterPath, "org.bluez.Adapter1", "Alias");
    Console.WriteLine($"ALIAS {alias}");
    return;
}

if (mode == "window-on")
{
    await SetBoolPropertyAsync(connection, adapterPath, "org.bluez.Adapter1", "Discoverable", true);
    await SetBoolPropertyAsync(connection, adapterPath, "org.bluez.Adapter1", "Pairable", true);
    Console.WriteLine("WINDOW on");
    return;
}

if (mode == "window-off")
{
    await SetBoolPropertyAsync(connection, adapterPath, "org.bluez.Adapter1", "Discoverable", false);
    Console.WriteLine("WINDOW off");
    return;
}

Console.WriteLine("USAGE get-alias|set-alias <path> <name>|window-on|window-off");

static Task<string> GetStringPropertyAsync(DBusConnection connection, string path, string iface, string property)
{
    using var writer = connection.GetMessageWriter();
    writer.WriteMethodCallHeader(
        destination: "org.bluez",
        path: path,
        @interface: "org.freedesktop.DBus.Properties",
        signature: "ss",
        member: "Get");
    writer.WriteString(iface);
    writer.WriteString(property);
    return connection.CallMethodAsync(
        writer.CreateMessage(),
        static (Message message, object? _) =>
        {
            Reader reader = message.GetBodyReader();
            return reader.ReadVariantValue().GetString();
        },
        null);
}

static Task SetStringPropertyAsync(DBusConnection connection, string path, string iface, string property, string value)
{
    using var writer = connection.GetMessageWriter();
    writer.WriteMethodCallHeader(
        destination: "org.bluez",
        path: path,
        @interface: "org.freedesktop.DBus.Properties",
        signature: "ssv",
        member: "Set");
    writer.WriteString(iface);
    writer.WriteString(property);
    writer.WriteVariantString(value);
    return connection.CallMethodAsync(writer.CreateMessage());
}

static Task SetBoolPropertyAsync(DBusConnection connection, string path, string iface, string property, bool value)
{
    using var writer = connection.GetMessageWriter();
    writer.WriteMethodCallHeader(
        destination: "org.bluez",
        path: path,
        @interface: "org.freedesktop.DBus.Properties",
        signature: "ssv",
        member: "Set");
    writer.WriteString(iface);
    writer.WriteString(property);
    writer.WriteVariantBool(value);
    return connection.CallMethodAsync(writer.CreateMessage());
}
