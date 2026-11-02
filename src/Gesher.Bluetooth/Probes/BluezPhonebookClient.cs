using Gesher.Application.Ports;
using Gesher.Bluetooth.Obex;
using Gesher.Core.Contacts;
using Gesher.Core.Devices;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Probes;

public sealed class BluezPhonebookClient : IPhonebookClient
{
    private static readonly TimeSpan TransferTimeout = TimeSpan.FromSeconds(45);

    private readonly BluezSystemConnection _system;
    private readonly ExclusivePhoneRegistry _registry;
    private readonly IDeviceInventory _inventory;

    public BluezPhonebookClient(
        BluezSystemConnection system,
        ExclusivePhoneRegistry registry,
        IDeviceInventory inventory)
    {
        _system = system ?? throw new ArgumentNullException(nameof(system));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
    }

    public async Task<IReadOnlyList<Contact>> FetchAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PhoneRegistration? registration = _registry.Current;
        if (registration is null)
        {
            return [];
        }

        DiscoveredDevice? device = await _inventory.FindByDeviceIdAsync(registration.DeviceId, cancellationToken);
        if (device is null || !device.Connected)
        {
            return [];
        }

        string? address = await ObexClient.ResolveRegisteredAddressAsync(_system.Connection, registration.DeviceId);
        if (address is null)
        {
            return [];
        }

        await using SessionBusConnection session = new();
        await session.ConnectAsync();
        ObjectPath sessionPath = await ObexClient.CreateSessionAsync(session.Connection, address, "pbap");
        string? tempFile = null;
        try
        {
            await ObexClient.SelectPhonebookAsync(session.Connection, sessionPath);
            ushort size = await ObexClient.GetPhonebookSizeAsync(session.Connection, sessionPath);
            if (size == 0)
            {
                return [];
            }

            tempFile = Path.Combine(Path.GetTempPath(), $"gesher-pbap-{Guid.NewGuid():N}.vcf");
            ushort maxCount = size > ContactBook.DefaultMaxContacts
                ? (ushort)ContactBook.DefaultMaxContacts
                : size;
            Dictionary<string, VariantValue> filters = new(StringComparer.Ordinal)
            {
                ["Format"] = VariantValue.String("vcard30"),
                ["MaxCount"] = VariantValue.UInt16(maxCount),
                ["Fields"] = VariantValue.Array(new[] { "FN", "N", "TEL" })
            };

            (ObjectPath transferPath, Dictionary<string, VariantValue> properties) =
                await ObexClient.PullAllAsync(session.Connection, sessionPath, tempFile, filters);

            string filename = ReadFilename(properties, tempFile);
            await ObexClient.WaitTransferCompleteAsync(
                session.Connection,
                transferPath,
                TransferTimeout,
                ObexClient.ReadTransferStatus(properties),
                cancellationToken);

            if (!string.Equals(filename, tempFile, StringComparison.Ordinal))
            {
                tempFile = filename;
            }

            string content = await ReadEphemeralAsync(tempFile, cancellationToken);
            return VCardParser.Parse(content);
        }
        finally
        {
            TryDelete(tempFile);
            try
            {
                await ObexClient.RemoveSessionAsync(session.Connection, sessionPath);
            }
            catch (DBusExceptionBase)
            {
            }
        }
    }

    private static string ReadFilename(Dictionary<string, VariantValue> properties, string fallback)
    {
        if (properties.TryGetValue("Filename", out VariantValue filename))
        {
            string value = filename.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return fallback;
    }

    private static async Task<string> ReadEphemeralAsync(string path, CancellationToken cancellationToken)
    {
        FileInfo info = new(path);
        if (!info.Exists)
        {
            throw new InvalidOperationException("OBEX transfer file missing.");
        }

        if (info.Length > VCardParser.MaxInputBytes)
        {
            throw new InvalidOperationException("OBEX transfer exceeds size limit.");
        }

        return await File.ReadAllTextAsync(path, cancellationToken);
    }

    private static void TryDelete(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
