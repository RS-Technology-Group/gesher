using Gesher.App.Presentation;
using Gesher.Contracts.V1;
using Tmds.DBus.Protocol;

namespace Gesher.App.Notifications;

public sealed class SessionStatusNotifier : IAsyncDisposable
{
    private const string Service = "org.freedesktop.Notifications";
    private const string ObjectPath = "/org/freedesktop/Notifications";
    private const string Interface = "org.freedesktop.Notifications";

    private readonly DBusConnection _connection = new(DBusAddress.Session!);
    private bool _connected;

    public async Task PublishAsync(SessionStateDto state, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureConnectedAsync();
        string summary = SessionStatusPresenter.Title(state);
        string body = SessionStatusPresenter.Description(state, call: null);
        MessageBuffer request;
        {
            MessageWriter writer = _connection.GetMessageWriter();
            try
            {
                writer.WriteMethodCallHeader(
                    destination: Service,
                    path: ObjectPath,
                    @interface: Interface,
                    signature: "susssasa{sv}i",
                    member: "Notify");
                writer.WriteString("Gesher");
                writer.WriteUInt32(0);
                writer.WriteString("gesher");
                writer.WriteString(summary);
                writer.WriteString(body);
                writer.WriteArray(Array.Empty<string>());
                writer.WriteDictionary(new Dictionary<string, VariantValue>(StringComparer.Ordinal)
                {
                    ["urgency"] = VariantValue.Byte(1),
                    ["category"] = VariantValue.String("device")
                });
                writer.WriteInt32(8000);
                request = writer.CreateMessage();
            }
            finally
            {
                writer.Dispose();
            }
        }

        try
        {
            await _connection.CallMethodAsync(request);
        }
        catch (Exception)
        {
        }
    }

    public ValueTask DisposeAsync()
    {
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task EnsureConnectedAsync()
    {
        if (_connected)
        {
            return;
        }

        await _connection.ConnectAsync();
        _connected = true;
    }
}
