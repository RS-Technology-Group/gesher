using Gesher.Bluetooth.DBus;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Obex;

internal static class ObexClient
{
    public const string Service = "org.bluez.obex";
    public const string ClientPath = "/org/bluez/obex";
    public const string ClientInterface = "org.bluez.obex.Client1";
    public const string PhonebookInterface = "org.bluez.obex.PhonebookAccess1";
    public const string TransferInterface = "org.bluez.obex.Transfer1";
    public const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    public static async Task<string?> ResolveRegisteredAddressAsync(
        DBusConnection systemConnection,
        DeviceId deviceId)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = systemConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: BluezProperties.Service,
                path: BluezProperties.RootPath,
                @interface: BluezProperties.ObjectManagerInterface,
                member: "GetManagedObjects");
            request = writer.CreateMessage();
        }

        return await systemConnection.CallMethodAsync(
            request,
            static (Message message, object? state) => FindAddress(message, (DeviceId)state!),
            deviceId);
    }

    public const string MessageAccessInterface = "org.bluez.obex.MessageAccess1";
    public const string MessageInterface = "org.bluez.obex.Message1";
    public const string SessionInterface = "org.bluez.obex.Session1";
    public const string ObjectManagerInterface = "org.freedesktop.DBus.ObjectManager";

    public static async Task<IReadOnlyList<(ObjectPath Path, string Destination, string Target)>> ListClientSessionsAsync(
        DBusConnection sessionConnection)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: "/",
                @interface: ObjectManagerInterface,
                member: "GetManagedObjects");
            request = writer.CreateMessage();
        }

        return await sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                List<(ObjectPath, string, string)> items = [];
                ArrayEnd objectsEnd = reader.ReadDictionaryStart();
                while (reader.HasNext(objectsEnd))
                {
                    ObjectPath path = reader.ReadObjectPath();
                    string destination = string.Empty;
                    string target = string.Empty;
                    bool isSession = false;
                    ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
                    while (reader.HasNext(interfacesEnd))
                    {
                        string iface = reader.ReadString();
                        Dictionary<string, VariantValue> props = reader.ReadDictionaryOfStringToVariantValue();
                        if (!string.Equals(iface, SessionInterface, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        isSession = true;
                        if (props.TryGetValue("Destination", out VariantValue dest))
                        {
                            destination = dest.GetString();
                        }

                        if (props.TryGetValue("Target", out VariantValue tgt))
                        {
                            target = tgt.GetString();
                        }
                    }

                    if (isSession)
                    {
                        items.Add((path, destination, target));
                    }
                }

                return (IReadOnlyList<(ObjectPath, string, string)>)items;
            },
            null);
    }

    public static async Task RemoveMapSessionsForAsync(
        DBusConnection sessionConnection,
        string address)
    {
        IReadOnlyList<(ObjectPath Path, string Destination, string Target)> sessions =
            await ListClientSessionsAsync(sessionConnection);
        foreach ((ObjectPath path, string destination, string target) in sessions)
        {
            string pathText = path.ToString();
            if (!pathText.Contains("/client/", StringComparison.Ordinal))
            {
                continue;
            }

            if (!string.Equals(destination, address, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!IsMapClientTarget(target))
            {
                continue;
            }

            try
            {
                await RemoveSessionAsync(sessionConnection, path);
            }
            catch (DBusExceptionBase)
            {
            }
        }
    }

    public static async Task<bool> IsMessageAccessAliveAsync(
        DBusConnection sessionConnection,
        ObjectPath sessionPath)
    {
        try
        {
            MessageBuffer request;
            {
                using MessageWriter writer = sessionConnection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: sessionPath,
                    @interface: MessageAccessInterface,
                    member: "ListFilterFields");
                request = writer.CreateMessage();
            }

            await sessionConnection.CallMethodAsync(request);
            return true;
        }
        catch (DBusExceptionBase)
        {
            return false;
        }
    }

    private static bool IsMapClientTarget(string target) =>
        string.Equals(target, "map", StringComparison.OrdinalIgnoreCase) ||
        target.Contains("1132", StringComparison.OrdinalIgnoreCase);

    public static async Task<ObjectPath> CreateSessionAsync(
        DBusConnection sessionConnection,
        string address,
        string target,
        byte? channel = null)
    {
        Dictionary<string, VariantValue> args = new(StringComparer.Ordinal)
        {
            ["Target"] = VariantValue.String(target)
        };
        if (channel is not null)
        {
            args["Channel"] = VariantValue.Byte(channel.Value);
        }

        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: ClientPath,
                @interface: ClientInterface,
                signature: "sa{sv}",
                member: "CreateSession");
            writer.WriteString(address);
            writer.WriteDictionary(args);
            request = writer.CreateMessage();
        }

        return await sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadObjectPath(),
            null);
    }

    public static Task SetFolderAsync(DBusConnection sessionConnection, ObjectPath sessionPath, string name)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: sessionPath,
                @interface: MessageAccessInterface,
                signature: "s",
                member: "SetFolder");
            writer.WriteString(name);
            request = writer.CreateMessage();
        }

        return sessionConnection.CallMethodAsync(request);
    }

    public static async Task<IReadOnlyList<(ObjectPath Path, Dictionary<string, VariantValue> Properties)>> ListMessagesAsync(
        DBusConnection sessionConnection,
        ObjectPath sessionPath,
        string folder,
        Dictionary<string, VariantValue> filters)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: sessionPath,
                @interface: MessageAccessInterface,
                signature: "sa{sv}",
                member: "ListMessages");
            writer.WriteString(folder);
            writer.WriteDictionary(filters);
            request = writer.CreateMessage();
        }

        return await sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                List<(ObjectPath, Dictionary<string, VariantValue>)> items = [];
                ArrayEnd end = reader.ReadArrayStart(DBusType.Struct);
                while (reader.HasNext(end))
                {
                    reader.AlignStruct();
                    ObjectPath path = reader.ReadObjectPath();
                    Dictionary<string, VariantValue> properties = reader.ReadDictionaryOfStringToVariantValue();
                    items.Add((path, properties));
                }

                return (IReadOnlyList<(ObjectPath, Dictionary<string, VariantValue>)>)items;
            },
            null);
    }

    public static async Task<(ObjectPath TransferPath, Dictionary<string, VariantValue> Properties)> PushMessageAsync(
        DBusConnection sessionConnection,
        ObjectPath sessionPath,
        string sourceFile,
        string folder,
        Dictionary<string, VariantValue> args)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: sessionPath,
                @interface: MessageAccessInterface,
                signature: "ssa{sv}",
                member: "PushMessage");
            writer.WriteString(sourceFile);
            writer.WriteString(folder);
            writer.WriteDictionary(args);
            request = writer.CreateMessage();
        }

        return await sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                ObjectPath transfer = reader.ReadObjectPath();
                Dictionary<string, VariantValue> properties = reader.ReadDictionaryOfStringToVariantValue();
                return (transfer, properties);
            },
            null);
    }

    public static async Task<(ObjectPath TransferPath, Dictionary<string, VariantValue> Properties)> GetMessageAsync(
        DBusConnection sessionConnection,
        ObjectPath messagePath,
        string targetFile,
        bool attachment)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: messagePath,
                @interface: MessageInterface,
                signature: "sb",
                member: "Get");
            writer.WriteString(targetFile);
            writer.WriteBool(attachment);
            request = writer.CreateMessage();
        }

        return await sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                ObjectPath transfer = reader.ReadObjectPath();
                Dictionary<string, VariantValue> properties = reader.ReadDictionaryOfStringToVariantValue();
                return (transfer, properties);
            },
            null);
    }

    public static Task RemoveSessionAsync(DBusConnection sessionConnection, ObjectPath sessionPath)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: ClientPath,
                @interface: ClientInterface,
                signature: "o",
                member: "RemoveSession");
            writer.WriteObjectPath(sessionPath);
            request = writer.CreateMessage();
        }

        return sessionConnection.CallMethodAsync(request);
    }

    public static Task SelectPhonebookAsync(
        DBusConnection sessionConnection,
        ObjectPath sessionPath,
        string location = "int",
        string phonebook = "pb")
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: sessionPath,
                @interface: PhonebookInterface,
                signature: "ss",
                member: "Select");
            writer.WriteString(location);
            writer.WriteString(phonebook);
            request = writer.CreateMessage();
        }

        return sessionConnection.CallMethodAsync(request);
    }

    public static Task<ushort> GetPhonebookSizeAsync(DBusConnection sessionConnection, ObjectPath sessionPath)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: sessionPath,
                @interface: PhonebookInterface,
                member: "GetSize");
            request = writer.CreateMessage();
        }

        return sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadUInt16(),
            null);
    }

    public static async Task<(ObjectPath TransferPath, Dictionary<string, VariantValue> Properties)> PullAllAsync(
        DBusConnection sessionConnection,
        ObjectPath sessionPath,
        string targetFile,
        Dictionary<string, VariantValue> filters)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: sessionPath,
                @interface: PhonebookInterface,
                signature: "sa{sv}",
                member: "PullAll");
            writer.WriteString(targetFile);
            writer.WriteDictionary(filters);
            request = writer.CreateMessage();
        }

        return await sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) =>
            {
                Reader reader = message.GetBodyReader();
                ObjectPath transfer = reader.ReadObjectPath();
                Dictionary<string, VariantValue> properties = reader.ReadDictionaryOfStringToVariantValue();
                return (transfer, properties);
            },
            null);
    }

    public static Task<string> GetTransferStringPropertyAsync(
        DBusConnection sessionConnection,
        ObjectPath transferPath,
        string property)
    {
        MessageBuffer request;
        {
            using MessageWriter writer = sessionConnection.GetMessageWriter();
            writer.WriteMethodCallHeader(
                destination: Service,
                path: transferPath,
                @interface: PropertiesInterface,
                signature: "ss",
                member: "Get");
            writer.WriteString(TransferInterface);
            writer.WriteString(property);
            request = writer.CreateMessage();
        }

        return sessionConnection.CallMethodAsync(
            request,
            static (Message message, object? _) => message.GetBodyReader().ReadVariantValue().GetString(),
            null);
    }

    public static Task WaitTransferCompleteAsync(
        DBusConnection sessionConnection,
        ObjectPath transferPath,
        TimeSpan timeout,
        CancellationToken cancellationToken) =>
        WaitTransferCompleteAsync(sessionConnection, transferPath, timeout, initialStatus: null, cancellationToken);

    public static async Task WaitTransferCompleteAsync(
        DBusConnection sessionConnection,
        ObjectPath transferPath,
        TimeSpan timeout,
        string? initialStatus,
        CancellationToken cancellationToken)
    {
        if (IsTransferTerminal(initialStatus, out bool initialOk))
        {
            if (initialOk)
            {
                return;
            }

            throw new InvalidOperationException("OBEX transfer failed.");
        }

        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? status;
            try
            {
                status = await GetTransferStringPropertyAsync(sessionConnection, transferPath, "Status");
            }
            catch (DBusExceptionBase ex) when (IsUnknownObject(ex))
            {
                return;
            }

            if (IsTransferTerminal(status, out bool ok))
            {
                if (ok)
                {
                    return;
                }

                throw new InvalidOperationException("OBEX transfer failed.");
            }

            await Task.Delay(100, cancellationToken);
        }

        throw new TimeoutException("OBEX transfer timed out.");
    }

    public static string? ReadTransferStatus(Dictionary<string, VariantValue> properties)
    {
        if (!properties.TryGetValue("Status", out VariantValue status))
        {
            return null;
        }

        string value = status.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool IsTransferTerminal(string? status, out bool success)
    {
        if (string.Equals(status, "complete", StringComparison.Ordinal))
        {
            success = true;
            return true;
        }

        if (string.Equals(status, "error", StringComparison.Ordinal))
        {
            success = false;
            return true;
        }

        success = false;
        return false;
    }

    private static bool IsUnknownObject(DBusExceptionBase exception)
    {
        if (exception is DBusErrorReplyException reply)
        {
            return string.Equals(reply.ErrorName, "org.freedesktop.DBus.Error.UnknownObject", StringComparison.Ordinal);
        }

        return exception.Message.Contains("UnknownObject", StringComparison.Ordinal);
    }

    private static string? FindAddress(Message message, DeviceId deviceId)
    {
        Reader reader = message.GetBodyReader();
        ArrayEnd objectsEnd = reader.ReadDictionaryStart();
        while (reader.HasNext(objectsEnd))
        {
            string path = reader.ReadObjectPathAsString();
            bool isDevice = false;
            ArrayEnd interfacesEnd = reader.ReadDictionaryStart();
            while (reader.HasNext(interfacesEnd))
            {
                string interfaceName = reader.ReadString();
                _ = reader.ReadDictionaryOfStringToVariantValue();
                if (string.Equals(interfaceName, BluezProperties.DeviceInterface, StringComparison.Ordinal))
                {
                    isDevice = true;
                }
            }

            if (!isDevice)
            {
                continue;
            }

            string bondKey = ExtractBondKey(path);
            if (bondKey.Length > 0 && DeviceId.FromBondKey(bondKey).Equals(deviceId))
            {
                return bondKey;
            }
        }

        return null;
    }

    private static string ExtractBondKey(string path)
    {
        const string marker = "/dev_";
        int index = path.LastIndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return string.Empty;
        }

        return path[(index + marker.Length)..].Replace("_", ":", StringComparison.Ordinal);
    }
}
