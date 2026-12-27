using System.Threading.Channels;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.IntegrationTests;

internal sealed class FakeDesktop : IPathMethodHandler
{
    public string Path => "/org/freedesktop/Notifications";
    public bool HandlesChildPaths => false;
    internal Channel<(string Summary, string Body)> Bodies { get; } = Channel.CreateUnbounded<(string, string)>();
    internal Channel<string[]> Actions { get; } = Channel.CreateUnbounded<string[]>();
    internal Channel<(string App, string Icon)> Headers { get; } = Channel.CreateUnbounded<(string, string)>();
    internal Channel<uint> ClosedIds { get; } = Channel.CreateUnbounded<uint>();
    internal TaskCompletionSource<uint> Closed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal static void Lock(DBusConnection connection)
    {
        using MessageWriter writer = connection.GetMessageWriter();
        writer.WriteSignalHeader(destination: null, path: "/org/gnome/ScreenSaver",
            @interface: "org.gnome.ScreenSaver", member: "ActiveChanged", signature: "b");
        writer.WriteBool(true);
        Assert.True(connection.TrySendMessage(writer.CreateMessage()));
    }

    internal static void Click(DBusConnection connection, string action = "default")
    {
        Send("ActivationToken", "synthetic-window-token");
        Send("ActionInvoked", action);

        using MessageWriter closed = connection.GetMessageWriter();
        closed.WriteSignalHeader(destination: null, path: "/org/freedesktop/Notifications",
            @interface: "org.freedesktop.Notifications", member: "NotificationClosed", signature: "uu");
        closed.WriteUInt32(123);
        closed.WriteUInt32(2);
        Assert.True(connection.TrySendMessage(closed.CreateMessage()));

        void Send(string member, string value)
        {
            using MessageWriter writer = connection.GetMessageWriter();
            writer.WriteSignalHeader(destination: null, path: "/org/freedesktop/Notifications",
                @interface: "org.freedesktop.Notifications", member: member, signature: "us");
            writer.WriteUInt32(123);
            writer.WriteString(value);
            Assert.True(connection.TrySendMessage(writer.CreateMessage()));
        }
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        Reader reader = context.Request.GetBodyReader();
        if (context.Request.MemberAsString == "Notify")
        {
            string app = reader.ReadString();
            _ = reader.ReadUInt32();
            Headers.Writer.TryWrite((app, reader.ReadString()));
            string summary = reader.ReadString();
            string body = reader.ReadString();
            string[] actions = reader.ReadArrayOfString();
            using MessageWriter writer = context.CreateReplyWriter("u");
            writer.WriteUInt32(123);
            context.Reply(writer.CreateMessage());
            Actions.Writer.TryWrite(actions);
            Bodies.Writer.TryWrite((summary, body));
        }
        else if (context.Request.MemberAsString == "CloseNotification")
        {
            uint id = reader.ReadUInt32();
            Closed.TrySetResult(id);
            ClosedIds.Writer.TryWrite(id);
            using MessageWriter writer = context.CreateReplyWriter("");
            context.Reply(writer.CreateMessage());
        }
        else
        {
            context.ReplyUnknownMethodError();
        }

        return ValueTask.CompletedTask;
    }
}

/// <summary>Records what the daemon sends to the app.</summary>
internal sealed class FakeApp : IPathMethodHandler
{
    public string Path => "/dev/gesher/App";
    public bool HandlesChildPaths => false;
    internal Channel<(string Action, string Code, string WindowToken)> Opened { get; } =
        Channel.CreateUnbounded<(string, string, string)>();

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        Assert.Equal("sava{sv}", context.Request.SignatureAsString);
        Reader reader = context.Request.GetBodyReader();
        string action = reader.ReadString();
        string code = Assert.Single(reader.ReadArrayOfVariantValue()).GetString();
        string token = reader.ReadDictionaryOfStringToVariantValue()["activation-token"].GetString();
        using MessageWriter writer = context.CreateReplyWriter("");
        context.Reply(writer.CreateMessage());
        Opened.Writer.TryWrite((action, code, token));
        return ValueTask.CompletedTask;
    }
}
