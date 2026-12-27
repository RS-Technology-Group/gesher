using Tmds.DBus.Protocol;

namespace Gesher.App.Tests.Tray;

internal delegate void WriteBody(ref MessageWriter writer);

/// <summary>Counts icon registrations on a private bus.</summary>
internal sealed class FakeWatcher : IPathMethodHandler, IDisposable
{
    private readonly DBusConnection _connection;
    private int _registrations;

    private FakeWatcher(string address) => _connection = new DBusConnection(address);

    public int Registrations => _registrations;

    public string? RegisteredService { get; private set; }

    public string Path => "/StatusNotifierWatcher";

    public bool HandlesChildPaths => false;

    public static async Task<FakeWatcher> StartAsync(string address)
    {
        FakeWatcher watcher = new(address);
        await watcher._connection.ConnectAsync();
        watcher._connection.AddMethodHandler(watcher);
        await watcher._connection.RequestNameAsync("org.kde.StatusNotifierWatcher");
        return watcher;
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.Request.MemberAsString != "RegisterStatusNotifierItem")
        {
            context.ReplyUnknownMethodError();
            return ValueTask.CompletedTask;
        }

        RegisteredService = context.Request.GetBodyReader().ReadString();
        Interlocked.Increment(ref _registrations);
        using MessageWriter writer = context.CreateReplyWriter(string.Empty);
        context.Reply(writer.CreateMessage());
        return ValueTask.CompletedTask;
    }

    public async Task<T> CallAsync<T>(
        string service,
        string path,
        string @interface,
        string member,
        string signature,
        WriteBody body,
        MessageValueReader<T> read)
    {
        MessageBuffer request = Create(service, path, @interface, member, signature, body);
        return await _connection.CallMethodAsync(request, read, null).WaitAsync(TimeSpan.FromSeconds(10));
    }

    public async Task<IDisposable> WatchAsync(string path, string member, Action received) =>
        await _connection.AddMatchAsync(
            new MatchRule { Type = MessageType.Signal, Path = path, Member = member },
            static (Message _, object? _) => true,
            signal =>
            {
                if (signal.HasValue)
                {
                    received();
                }
            },
            false,
            ObserverFlags.None,
            null);

    public void Dispose() => _connection.Dispose();

    private MessageBuffer Create(
        string service, string path, string @interface, string member, string signature, WriteBody body)
    {
        MessageWriter writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(
                destination: service, path: path, @interface: @interface, member: member, signature: signature);
            body(ref writer);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }
}

/// <summary>Keeps unit file state in memory instead of changing the real user manager.</summary>
internal sealed class FakeSystemd : IPathMethodHandler, IDisposable
{
    private readonly DBusConnection _connection;

    private FakeSystemd(string address) => _connection = new DBusConnection(address);

    public HashSet<string> Enabled { get; } = [];

    public bool Fail { get; set; }

    public int Reloads { get; private set; }

    public string Path => "/org/freedesktop/systemd1";

    public bool HandlesChildPaths => false;

    public static async Task<FakeSystemd> StartAsync(string address)
    {
        FakeSystemd systemd = new(address);
        await systemd._connection.ConnectAsync();
        systemd._connection.AddMethodHandler(systemd);
        await systemd._connection.RequestNameAsync("org.freedesktop.systemd1");
        return systemd;
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (Fail)
        {
            context.ReplyError("org.freedesktop.DBus.Error.AccessDenied", "Synthetic failure.");
            return ValueTask.CompletedTask;
        }

        Reader reader = context.Request.GetBodyReader();
        switch (context.Request.MemberAsString, context.Request.SignatureAsString)
        {
            case ("GetUnitFileState", "s"):
            {
                using MessageWriter writer = context.CreateReplyWriter("s");
                writer.WriteString(Enabled.Contains(reader.ReadString()) ? "enabled" : "disabled");
                context.Reply(writer.CreateMessage());
                break;
            }
            case ("EnableUnitFiles", "asbb"):
            {
                Enabled.UnionWith(reader.ReadArrayOfString());
                using MessageWriter writer = context.CreateReplyWriter("ba(sss)");
                writer.WriteBool(true);
                writer.WriteArrayEnd(writer.WriteArrayStart(DBusType.Struct));
                context.Reply(writer.CreateMessage());
                break;
            }
            case ("DisableUnitFiles", "asb"):
            {
                Enabled.ExceptWith(reader.ReadArrayOfString());
                using MessageWriter writer = context.CreateReplyWriter("a(sss)");
                writer.WriteArrayEnd(writer.WriteArrayStart(DBusType.Struct));
                context.Reply(writer.CreateMessage());
                break;
            }
            case ("Reload", _):
            {
                Reloads++;
                using MessageWriter writer = context.CreateReplyWriter(string.Empty);
                context.Reply(writer.CreateMessage());
                break;
            }
            default:
                context.ReplyUnknownMethodError();
                break;
        }

        return ValueTask.CompletedTask;
    }

    public void Dispose() => _connection.Dispose();
}
