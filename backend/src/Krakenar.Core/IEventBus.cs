namespace Krakenar.Core;

public interface IEventBus
{
  Task PublishAsync(DomainEvent @event, Guid? id = null, ActivityContext? linkedContext = null, CancellationToken cancellationToken = default);
}
