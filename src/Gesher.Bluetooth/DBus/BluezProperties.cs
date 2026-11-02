using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.DBus;

internal static class BluezProperties
{
    public const string Service = "org.bluez";
    public const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    public const string ObjectManagerInterface = "org.freedesktop.DBus.ObjectManager";
    public const string AdapterInterface = "org.bluez.Adapter1";
    public const string DeviceInterface = "org.bluez.Device1";
    public const string RootPath = "/";

    public static Task<string> GetStringAsync(DBusConnection connection, string path, string iface, string property)
    {
        using MessageWriter writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: Service,
            path: path,
            @interface: PropertiesInterface,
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

    public static Task SetStringAsync(DBusConnection connection, string path, string iface, string property, string value)
    {
        using MessageWriter writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: Service,
            path: path,
            @interface: PropertiesInterface,
            signature: "ssv",
            member: "Set");
        writer.WriteString(iface);
        writer.WriteString(property);
        writer.WriteVariantString(value);
        return connection.CallMethodAsync(writer.CreateMessage());
    }

    public static Task SetBoolAsync(DBusConnection connection, string path, string iface, string property, bool value)
    {
        using MessageWriter writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: Service,
            path: path,
            @interface: PropertiesInterface,
            signature: "ssv",
            member: "Set");
        writer.WriteString(iface);
        writer.WriteString(property);
        writer.WriteVariantBool(value);
        return connection.CallMethodAsync(writer.CreateMessage());
    }

    public static Task<uint> GetUInt32Async(DBusConnection connection, string path, string iface, string property)
    {
        using MessageWriter writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: Service,
            path: path,
            @interface: PropertiesInterface,
            signature: "ss",
            member: "Get");
        writer.WriteString(iface);
        writer.WriteString(property);
        return connection.CallMethodAsync(
            writer.CreateMessage(),
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return reader.ReadVariantValue().GetUInt32();
            },
            null);
    }

    public static Task<bool> GetBoolAsync(DBusConnection connection, string path, string iface, string property)
    {
        using MessageWriter writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: Service,
            path: path,
            @interface: PropertiesInterface,
            signature: "ss",
            member: "Get");
        writer.WriteString(iface);
        writer.WriteString(property);
        return connection.CallMethodAsync(
            writer.CreateMessage(),
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                return reader.ReadVariantValue().GetBool();
            },
            null);
    }
}
