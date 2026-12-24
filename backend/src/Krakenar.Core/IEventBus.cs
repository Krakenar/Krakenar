namespace Krakenar.Core;

public interface IEventBus
{
  Task PublishAsync(DomainEvent @event, CancellationToken cancellationToken = default);
}
