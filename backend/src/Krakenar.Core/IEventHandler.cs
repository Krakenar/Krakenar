namespace Krakenar.Core;

public interface IEventHandler<TEvent> where TEvent : DomainEvent
{
  Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
}
