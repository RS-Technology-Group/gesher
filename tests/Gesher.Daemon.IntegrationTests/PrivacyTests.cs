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
    public async Task TransferFiles_ArePrivateBoundedAndRemovedOnExit()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }
        const UnixFileMode fileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        const UnixFileMode directoryMode = fileMode | UnixFileMode.UserExecute;
        DirectoryInfo root = Directory.CreateDirectory($"/dev/shm/gesher-{Guid.NewGuid():N}", directoryMode);
        try
        {
            string name;
            using (TransferFile input = new(root.FullName))
            {
                name = input.Filename;
                Assert.Equal(directoryMode, File.GetUnixFileMode(Path.GetDirectoryName(name)!));
                Assert.Equal(fileMode, File.GetUnixFileMode(name));
                await File.WriteAllTextAsync(name, "test");
                Assert.Equal("test", await input.ReadAsync(4, CancellationToken.None));
                await Assert.ThrowsAsync<InvalidOperationException>(() => input.ReadAsync(3, CancellationToken.None));
                using TransferFile output = new(root.FullName);
                Assert.NotEqual(name, output.Filename);
                await output.WriteAsync("synthetic", CancellationToken.None);
                Assert.Equal("synthetic", await File.ReadAllTextAsync(output.Filename));
            }
            Assert.False(File.Exists(name));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                using TransferFile file = new(root.FullName);
                await file.WriteAsync("test", new CancellationToken(true));
            });
            Assert.Empty(Directory.EnumerateFiles(Path.GetDirectoryName(name)!));
            using TransferFile original = new(root.FullName);
            File.Delete(original.Filename);
            File.CreateSymbolicLink(original.Filename, "unexpected");
            await Assert.ThrowsAsync<InvalidOperationException>(() => original.ReadAsync(8, CancellationToken.None));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void TransferStorage_RejectsLinkedDirectoryAndDisk()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string directory = Path.Combine(root.FullName, "gesher-obex");
            Directory.CreateSymbolicLink(directory, root.FullName);
            Assert.Throws<InvalidOperationException>(() => new TransferFile(root.FullName));
            Directory.Delete(directory);
            if (new DriveInfo(root.FullName).DriveFormat != "tmpfs")
            {
                Assert.Throws<InvalidOperationException>(() => new TransferFile(root.FullName));
                Assert.Empty(Directory.EnumerateFiles(directory));
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void MissingOrSharedRuntime_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => new TransferFile(null));
        Assert.Throws<InvalidOperationException>(() => new TransferFile("relative"));
        Assert.Throws<InvalidOperationException>(() => new TransferFile("/"));
    }
}
