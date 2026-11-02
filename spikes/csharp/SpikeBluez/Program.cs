using Tmds.DBus;

string mode = args.Length > 0 ? args[0] : "devices";

if (mode == "devices" || mode == "listen")
{
    using var connection = new Connection(Address.System);
    await connection.ConnectAsync();
    var manager = connection.CreateProxy<IObjectManager>("org.bluez", "/");
    var objects = await manager.GetManagedObjectsAsync();
    var devices = objects
        .Where(entry => entry.Value.ContainsKey("org.bluez.Device1"))
        .Select(entry => (Path: entry.Key, Properties: entry.Value["org.bluez.Device1"]))
        .ToList();

    foreach (var device in devices)
    {
        string name = GetString(device.Properties, "Name");
        string alias = GetString(device.Properties, "Alias");
        bool paired = GetBool(device.Properties, "Paired");
        bool connected = GetBool(device.Properties, "Connected");
        Console.WriteLine($"DEVICE {device.Path} Name={name} Alias={alias} Paired={paired} Connected={connected}");
    }

    if (mode == "listen")
    {
        int seconds = args.Length > 1 && int.TryParse(args[1], out int parsed) ? parsed : 30;
        var subscriptions = new List<IDisposable>();
        subscriptions.Add(await manager.WatchInterfacesAddedAsync(
            signal => Console.WriteLine($"INTERFACES-ADDED {signal.Item1} {string.Join(",", signal.Item2.Keys)}"),
            ex => Console.WriteLine($"ERROR {ex.GetType().Name}")));
        subscriptions.Add(await manager.WatchInterfacesRemovedAsync(
            signal => Console.WriteLine($"INTERFACES-REMOVED {signal.Item1} {string.Join(",", signal.Item2)}"),
            ex => Console.WriteLine($"ERROR {ex.GetType().Name}")));

        foreach (var device in devices)
        {
            var properties = connection.CreateProxy<IProperties>("org.bluez", device.Path);
            subscriptions.Add(await properties.WatchPropertiesChangedAsync(
                signal =>
                {
                    string summary = string.Join(",", signal.Item2.Select(item => $"{item.Key}={FormatValue(item.Value)}"));
                    Console.WriteLine($"PROPERTIES {device.Path} {signal.Item1} {summary}");
                },
                ex => Console.WriteLine($"ERROR {ex.GetType().Name}")));
        }

        Console.WriteLine($"LISTENING {seconds}s");
        await Task.Delay(TimeSpan.FromSeconds(seconds));
        foreach (var subscription in subscriptions)
        {
            subscription.Dispose();
        }
    }

    return;
}

if (mode == "obex")
{
    if (args.Length < 2)
    {
        Console.WriteLine("USAGE obex <device-address>");
        return;
    }

    using var connection = new Connection(Address.Session);
    await connection.ConnectAsync();
    var client = connection.CreateProxy<IObexClient>("org.bluez.obex", "/org/bluez/obex");
    try
    {
        var session = await client.CreateSessionAsync(args[1], new Dictionary<string, object> { ["Target"] = "map" });
        Console.WriteLine($"OBEX-MAP-SESSION-CREATED {session}");
        await client.RemoveSessionAsync(session);
        Console.WriteLine("OBEX-MAP-SESSION-REMOVED");
    }
    catch (DBusException ex)
    {
        Console.WriteLine($"OBEX-ERROR {ex.ErrorName} {ex.Message}");
    }

    return;
}

if (mode == "pbap")
{
    if (args.Length < 2)
    {
        Console.WriteLine("USAGE pbap <device-address>");
        return;
    }

    using var connection = new Connection(Address.Session);
    await connection.ConnectAsync();
    var client = connection.CreateProxy<IObexClient>("org.bluez.obex", "/org/bluez/obex");
    try
    {
        var session = await client.CreateSessionAsync(args[1], new Dictionary<string, object> { ["Target"] = "pbap" });
        Console.WriteLine($"PBAP-SESSION-CREATED {session}");
        var phonebook = connection.CreateProxy<IPhonebookAccess>("org.bluez.obex", session);
        await phonebook.SelectAsync("int", "pb");
        ushort size = await phonebook.GetSizeAsync();
        Console.WriteLine($"PBAP-PHONEBOOK-SIZE {size}");
        await client.RemoveSessionAsync(session);
        Console.WriteLine("PBAP-SESSION-REMOVED");
    }
    catch (DBusException ex)
    {
        Console.WriteLine($"PBAP-ERROR {ex.ErrorName} {ex.Message}");
    }

    return;
}

Console.WriteLine("USAGE devices|listen [seconds]|obex <device-address>|pbap <device-address>");

static string GetString(IDictionary<string, object> properties, string key) =>
    properties.TryGetValue(key, out object? value) ? value?.ToString() ?? "" : "";

static bool GetBool(IDictionary<string, object> properties, string key) =>
    properties.TryGetValue(key, out object? value) && value is bool result && result;

static string FormatValue(object value) => value switch
{
    string text => text,
    bool flag => flag.ToString(),
    _ => value.GetType().Name
};

[DBusInterface("org.freedesktop.DBus.ObjectManager")]
public interface IObjectManager : IDBusObject
{
    Task<IDictionary<ObjectPath, IDictionary<string, IDictionary<string, object>>>> GetManagedObjectsAsync();
    Task<IDisposable> WatchInterfacesAddedAsync(Action<(ObjectPath, IDictionary<string, IDictionary<string, object>>)> handler, Action<Exception>? onError = null);
    Task<IDisposable> WatchInterfacesRemovedAsync(Action<(ObjectPath, string[])> handler, Action<Exception>? onError = null);
}

[DBusInterface("org.freedesktop.DBus.Properties")]
public interface IProperties : IDBusObject
{
    Task<IDisposable> WatchPropertiesChangedAsync(Action<(string, IDictionary<string, object>, string[])> handler, Action<Exception>? onError = null);
}

[DBusInterface("org.bluez.obex.Client1")]
public interface IObexClient : IDBusObject
{
    Task<ObjectPath> CreateSessionAsync(string destination, IDictionary<string, object> args);
    Task RemoveSessionAsync(ObjectPath session);
}

[DBusInterface("org.bluez.obex.PhonebookAccess1")]
public interface IPhonebookAccess : IDBusObject
{
    Task SelectAsync(string location, string phonebook);
    Task<ushort> GetSizeAsync();
}
