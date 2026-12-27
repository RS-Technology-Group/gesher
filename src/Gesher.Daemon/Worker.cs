using Gesher.Application.Enrollment;
using Gesher.Application.Session;
using Gesher.Core.Devices;

namespace Gesher.Daemon;

public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly DeviceEventQueue _queue;
    private readonly DeviceEventProcessor _processor;
    private readonly EnrollmentService _enrollment;
    private readonly SessionController _session;
    private readonly AutoReconnector _autoReconnect;
    private int _healthTicks;

    public Worker(
        ILogger<Worker> logger,
        DeviceEventQueue queue,
        DeviceEventProcessor processor,
        EnrollmentService enrollment,
        SessionController session,
        AutoReconnector autoReconnect)
    {
        _logger = logger;
        _queue = queue;
        _processor = processor;
        _enrollment = enrollment;
        _session = session;
        _autoReconnect = autoReconnect;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Gesher daemon host started");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _autoReconnect.Tick();
                DeviceEvent? deviceEvent = await TryDequeueForOneSecondAsync(stoppingToken);
                if (deviceEvent is not null)
                {
                    await _processor.ProcessAsync(deviceEvent, stoppingToken);
                    continue;
                }

                await _enrollment.ExpireIfDueAsync(stoppingToken);
                _healthTicks++;
                if (_healthTicks >= 5)
                {
                    _healthTicks = 0;
                    await _session.EnsureSessionHealthAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to process device event ({ErrorType})", ex.GetType().Name);
            }
        }

        await _autoReconnect.SetPausedAsync(true);
    }

    private async Task<DeviceEvent?> TryDequeueForOneSecondAsync(CancellationToken stoppingToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(1));
        try
        {
            return await _queue.DequeueAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            return null;
        }
    }
}
