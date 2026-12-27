using System.Threading.Channels;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.IntegrationTests;

internal sealed class FakeDesktop : IPathMethodHandler
{
    public string Path => "/org/freedesktop/Notifications";
    public bool HandlesChildPaths => false;
    internal Channel<(string Summary, string Body)> Bodies { get; } = Channel.CreateUnbounded<(string, string)>();
    internal TaskCompletionSource<uint> Closed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal static void Lock(DBusConnection connection)
    {
        using MessageWriter writer = connection.GetMessageWriter();
        writer.WriteSignalHeader(destination: null, path: "/org/gnome/ScreenSaver",
            @interface: "org.gnome.ScreenSaver", member: "ActiveChanged", signature: "b");
        writer.WriteBool(true);
        Assert.True(connection.TrySendMessage(writer.CreateMessage()));
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        Reader reader = context.Request.GetBodyReader();
        if (context.Request.MemberAsString == "Notify")
        {
            _ = reader.ReadString();
            _ = reader.ReadUInt32();
            _ = reader.ReadString();
            string summary = reader.ReadString();
            string body = reader.ReadString();
            using MessageWriter writer = context.CreateReplyWriter("u");
            writer.WriteUInt32(123);
            context.Reply(writer.CreateMessage());
            Bodies.Writer.TryWrite((summary, body));
        }
        else if (context.Request.MemberAsString == "CloseNotification")
        {
            Closed.TrySetResult(reader.ReadUInt32());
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
