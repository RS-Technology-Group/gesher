namespace Gesher.Bluetooth.Obex;

internal sealed class TransferFile : IDisposable
{
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode PrivateDirectory = PrivateFile | UnixFileMode.UserExecute;
    private readonly FileStream _stream;

    internal TransferFile() : this(Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR")) { }

    internal TransferFile(string? runtime)
    {
        if (!OperatingSystem.IsLinux() || string.IsNullOrWhiteSpace(runtime)
            || !Path.IsPathFullyQualified(runtime) || Path.GetFullPath(runtime) != runtime
            || !IsPrivateDirectory(runtime))
        {
            throw new InvalidOperationException("OBEX requires a private Linux runtime directory.");
        }

        string directory = Path.Combine(runtime, "gesher-obex");
        Directory.CreateDirectory(directory, PrivateDirectory);
        if (!IsPrivateDirectory(directory) || new DriveInfo(directory).DriveFormat != "tmpfs")
        {
            throw new InvalidOperationException("OBEX requires private tmpfs storage.");
        }

        _stream = new FileStream(Path.Combine(directory, Guid.NewGuid().ToString("N")), new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.ReadWrite,
            Share = FileShare.ReadWrite,
            UnixCreateMode = PrivateFile,
            Options = FileOptions.DeleteOnClose | FileOptions.Asynchronous
        });
    }

    internal string Filename => _stream.Name;

    internal async Task WriteAsync(string content, CancellationToken token)
    {
        await _stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes(content), token);
        await _stream.FlushAsync(token);
    }

    internal Task<string> ReadAsync(int limit, CancellationToken token) =>
        TransferInput.ReadAsync(_stream, limit, token);

    public void Dispose() => _stream.Dispose();

    private static bool IsPrivateDirectory(string path) =>
        OperatingSystem.IsLinux() && new DirectoryInfo(path).LinkTarget is null &&
        File.GetUnixFileMode(path) == PrivateDirectory;
}
