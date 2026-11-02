using System.Diagnostics;
using System.Text;

namespace Gesher.Daemon.IntegrationTests.FakeBluez;

public sealed class PrivateDBusDaemon : IAsyncDisposable
{
    private readonly Process _process;

    private PrivateDBusDaemon(Process process, string address)
    {
        _process = process;
        Address = address;
    }

    public string Address { get; }

    public static async Task<PrivateDBusDaemon> StartAsync(CancellationToken cancellationToken)
    {
        ProcessStartInfo startInfo = new()
        {
            FileName = "dbus-daemon",
            Arguments = "--session --print-address=1 --nofork",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        Process process = new() { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start dbus-daemon.");
        }

        StringBuilder addressBuilder = new();
        using CancellationTokenRegistration registration = cancellationToken.Register(() =>
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
            }
        });

        string? line = await process.StandardOutput.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(line))
        {
            string error = await process.StandardError.ReadToEndAsync(cancellationToken);
            process.Kill(entireProcessTree: true);
            throw new InvalidOperationException($"dbus-daemon did not print an address. stderr={error}");
        }

        addressBuilder.Append(line.Trim());
        return new PrivateDBusDaemon(process, addressBuilder.ToString());
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
        }

        _process.Dispose();
        return ValueTask.CompletedTask;
    }
}
