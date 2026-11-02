using System.Diagnostics;
using Gesher.Application.Ports;
using Microsoft.Extensions.Logging;

namespace Gesher.Daemon.Pairing;

public sealed class ShellAncsSolicitAdvertiser : IAncsSolicitAdvertiser
{
    private readonly ILogger<ShellAncsSolicitAdvertiser> _logger;
    private readonly object _gate = new();
    private Process? _process;

    public ShellAncsSolicitAdvertiser(ILogger<ShellAncsSolicitAdvertiser> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task StartAsync(TimeSpan duration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int seconds = Math.Clamp((int)Math.Ceiling(duration.TotalSeconds), 30, 600);
        string? script = ResolveSolicitScript();
        if (script is null)
        {
            _logger.LogInformation("ANCS solicit script not found");
            return Task.CompletedTask;
        }

        lock (_gate)
        {
            StopProcessUnlocked();
            try
            {
                ProcessStartInfo psi = new()
                {
                    FileName = script,
                    Arguments = seconds.ToString(),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                _process = Process.Start(psi);
                _logger.LogInformation(
                    "ANCS solicit started for {Seconds}s via {Script} (Share System prompt)",
                    seconds,
                    script);
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "ANCS solicit failed to start");
            }
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            StopProcessUnlocked();
        }

        try
        {
            ProcessStartInfo psi = new()
            {
                FileName = "bluetoothctl",
                Arguments = "advertise off",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using Process? stop = Process.Start(psi);
            stop?.WaitForExit(3000);
        }
        catch
        {
        }

        return Task.CompletedTask;
    }

    private void StopProcessUnlocked()
    {
        if (_process is null)
        {
            return;
        }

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
        finally
        {
            _process.Dispose();
            _process = null;
        }
    }

    private static string? ResolveSolicitScript()
    {
        string[] candidates =
        [
            "/usr/lib/gesher/scripts/advertise-ancs-solicit.sh",
            Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..", "..", "scripts", "advertise-ancs-solicit.sh")),
            Path.Combine(Environment.CurrentDirectory, "scripts", "advertise-ancs-solicit.sh")
        ];

        foreach (string path in candidates)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }
}
