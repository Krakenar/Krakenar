namespace Krakenar.Core;

public interface IEventBus
{
  Task PublishAsync(DomainEvent @event, ActivityContext? linkedContext = null, CancellationToken cancellationToken = default);
}
