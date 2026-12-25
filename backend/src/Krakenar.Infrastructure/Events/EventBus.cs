using Krakenar.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Infrastructure.Events;

public class EventBus : IEventBus
{
  protected virtual string HandlerName { get; } = "HandleAsync";
  protected virtual IServiceProvider ServiceProvider { get; }

  public EventBus(IServiceProvider serviceProvider)
  {
    ServiceProvider = serviceProvider;
  }

  public virtual async Task PublishAsync(DomainEvent @event, long? eventId, Guid? id, ActivityContext? linkedContext, CancellationToken cancellationToken)
  {
    string name = @event.GetType().Name;
    using Activity? activity = linkedContext is { } context ? KrakenarActivity.Start(name, context) : KrakenarActivity.Start(name);
    activity?.SetTag("krakenar.domain_event.name", name);
    if (id.HasValue)
    {
      activity?.SetTag("krakenar.domain_event.id", id.Value);
    }
    if (eventId.HasValue)
    {
      activity?.SetTag("krakenar.domain_event.event_id", eventId.Value);
    }

    try
    {
      await PublishHandlersAsync(@event, cancellationToken);
    }
    catch (Exception exception)
    {
      KrakenarActivity.Fail(activity, exception);
      throw;
    }
  }

  private async Task PublishHandlersAsync(DomainEvent @event, CancellationToken cancellationToken)
  {
    IReadOnlyCollection<object> handlers = await GetHandlersAsync(@event, cancellationToken);
    if (handlers.Count > 0)
    {
      Type[] parameterTypes = [@event.GetType(), typeof(CancellationToken)];

      object[] parameters = [@event, cancellationToken];
      foreach (object handler in handlers)
      {
        Type handlerType = handler.GetType();
        MethodInfo handle = handlerType.GetMethod(HandlerName, parameterTypes)
          ?? throw new InvalidOperationException($"The handler {handlerType} must define a '{HandlerName}' method.");

        object? result;
        try
        {
          result = handle.Invoke(handler, parameters);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
          ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
          throw;
        }

        if (result is not Task task)
        {
          throw new InvalidOperationException($"The handler {handlerType} {HandlerName} method must return a {nameof(Task)}.");
        }

        await task;
      }
    }
  }

  protected virtual async Task<IReadOnlyCollection<object>> GetHandlersAsync(DomainEvent @event, CancellationToken cancellationToken)
  {
    return ServiceProvider.GetServices(typeof(IEventHandler<>).MakeGenericType(@event.GetType()))
      .Where(handler => handler is not null)
      .Select(handler => handler!)
      .ToList()
      .AsReadOnly();
  }
}
