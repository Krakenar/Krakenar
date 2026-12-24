namespace Krakenar.Infrastructure.Events;

public interface IOutboxWorker
{
  Task PublishAsync(CancellationToken cancellationToken = default);
}
