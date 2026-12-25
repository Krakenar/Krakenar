namespace Krakenar.Core;

public interface IEventBus
{
  Task PublishAsync(
    DomainEvent @event,
    long? eventId = null,
    Guid? id = null,
    ActivityContext? linkedContext = null,
    CancellationToken cancellationToken = default); // TODO(fpion): refactor
}
