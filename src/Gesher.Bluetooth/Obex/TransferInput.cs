using System.Text;
using Tmds.DBus.Protocol;

namespace Gesher.Bluetooth.Obex;

internal static class TransferInput
{
    internal static void ValidateFilename(Dictionary<string, VariantValue> properties, string requested)
    {
        if (properties.TryGetValue("Filename", out VariantValue filename)
            && !string.Equals(filename.GetString(), requested, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Unexpected OBEX transfer filename.");
        }
    }

    internal static async Task<string> ReadAsync(FileStream stream, int limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (new FileInfo(stream.Name).LinkTarget is not null)
        {
            throw new InvalidOperationException("Unexpected OBEX transfer link.");
        }

        stream.Position = 0;
        long length = stream.Length;
        if (length > limit)
        {
            throw new InvalidOperationException("OBEX transfer exceeds size limit.");
        }

        // Bound the read even if the file grows after the length check.
        byte[] bytes = new byte[(int)length];
        await stream.ReadExactlyAsync(bytes, cancellationToken);
        if (stream.Length != length)
        {
            throw new InvalidOperationException("OBEX transfer changed during read.");
        }

        int offset = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0;
        return Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset);
    }
}
