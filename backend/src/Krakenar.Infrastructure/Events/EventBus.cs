using Krakenar.Core;
using Microsoft.Extensions.DependencyInjection;
using System.Runtime.ExceptionServices;

namespace Krakenar.Infrastructure.Events;

public class EventBus : IEventBus
{
  protected virtual string HandlerName { get; } = "HandleAsync";
  protected virtual IServiceProvider ServiceProvider { get; }

  public EventBus(IServiceProvider serviceProvider)
  {
    ServiceProvider = serviceProvider;
  }

  //public virtual async Task PublishAsync(DomainEvent @event, CancellationToken cancellationToken)
  //{
  //  IReadOnlyCollection<object> handlers = await GetHandlersAsync(@event, cancellationToken);
  //  if (handlers.Count > 0)
  //  {
  //    Type[] parameterTypes = [@event.GetType(), typeof(CancellationToken)];
  //    object[] parameters = [@event, cancellationToken];
  //    foreach (object handler in handlers)
  //    {
  //      Type handlerType = handler.GetType();
  //      MethodInfo handle = handlerType.GetMethod(HandlerName, parameterTypes)
  //        ?? throw new InvalidOperationException($"The handler {handlerType} must define a '{HandlerName}' method.");
  //      if (handle.Invoke(handler, parameters) is Task task)
  //      {
  //        await task;
  //      }
  //      else
  //      {
  //        throw new InvalidOperationException($"The handler {handlerType} {HandlerName} method must return a {nameof(Task)}.");
  //      }
  //    }
  //  }
  //} // TODO(fpion): validate; we would have the same issue in CommandBus & QueryBus.

  public virtual async Task PublishAsync(DomainEvent @event, CancellationToken cancellationToken)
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
        if (result is Task task)
        {
          await task;
        }
        else
        {
          throw new InvalidOperationException($"The handler {handlerType} {HandlerName} method must return a {nameof(Task)}.");
        }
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
