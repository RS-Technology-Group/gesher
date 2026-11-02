namespace Gesher.Application.Ports;

public interface IEnrollmentWindow
{
    Task OpenAsync(CancellationToken cancellationToken);

    Task CloseAsync(CancellationToken cancellationToken);
}
