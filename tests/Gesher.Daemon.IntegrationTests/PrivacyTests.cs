using Gesher.Bluetooth.Obex;
using Tmds.DBus.Protocol;

namespace Gesher.Daemon.IntegrationTests;

public sealed class PrivacyTests
{
    [Fact]
    public void UnexpectedTransferName_IsRejected()
    {
        const string requested = "/synthetic/incoming";
        TransferInput.ValidateFilename([], requested);
        TransferInput.ValidateFilename(new() { ["Filename"] = VariantValue.String(requested) }, requested);
        Assert.Throws<InvalidOperationException>(() =>
            TransferInput.ValidateFilename(new() { ["Filename"] = VariantValue.String("/synthetic/other") }, requested));
    }

    [Fact]
    public async Task TransferRead_EnforcesByteLimitAndRejectsLinks()
    {
        DirectoryInfo dir = Directory.CreateTempSubdirectory();
        try
        {
            string file = Path.Combine(dir.FullName, "sample");
            string link = Path.Combine(dir.FullName, "link");
            await File.WriteAllTextAsync(file, "test");
            File.CreateSymbolicLink(link, file);
            Assert.Equal("test", await TransferInput.ReadAsync(file, 4, CancellationToken.None));
            await Assert.ThrowsAsync<InvalidOperationException>(() => TransferInput.ReadAsync(file, 3, CancellationToken.None));
            await Assert.ThrowsAsync<InvalidOperationException>(() => TransferInput.ReadAsync(link, 4, CancellationToken.None));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                TransferInput.ReadAsync(file, 4, new CancellationToken(true)));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
