using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Cqrs;

public class CommandBus : ICommandBus
{
  protected const string HandlerName = nameof(ICommandHandler<,>.HandleAsync);

  protected virtual IServiceProvider ServiceProvider { get; }

  public CommandBus(IServiceProvider serviceProvider)
  {
    ServiceProvider = serviceProvider;
  }

  public virtual async Task<TResult> ExecuteAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
  {
    string name = command.GetType().Name;
    using Activity? activity = KrakenarActivitySource.Instance.StartActivity(name);
    if (activity is not null)
    {
      activity.SetTag("krakenar.cqrs.type", "command");
      activity.SetTag("krakenar.cqrs.name", name);
    }

    try
    {
      return await ExecuteHandlerAsync(command, cancellationToken);
    }
    catch (Exception exception)
    {
      if (activity is not null)
      {
        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.AddException(exception);
      }
      throw;
    }
  }

  protected virtual async Task<TResult> ExecuteHandlerAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
  {
    object handler = await GetHandlerAsync(command, cancellationToken);

    Type[] parameterTypes = [command.GetType(), typeof(CancellationToken)];
    Type handlerType = handler.GetType();
    MethodInfo handle = handlerType.GetMethod(HandlerName, parameterTypes)
      ?? throw new InvalidOperationException($"The handler {handlerType} must define a '{HandlerName}' method.");

    object[] parameters = [command, cancellationToken];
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

    if (result is not Task<TResult> task)
    {
      throw new InvalidOperationException($"The handler {handlerType} {HandlerName} method must return a {nameof(Task)}.");
    }

    return await task;
  }

  protected virtual async Task<object> GetHandlerAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
  {
    Type commandType = command.GetType();
    IEnumerable<object> handlers = ServiceProvider.GetServices(typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResult)))
      .Where(handler => handler is not null)
      .Select(handler => handler!);
    int count = handlers.Count();
    if (count != 1)
    {
      StringBuilder message = new StringBuilder("Exactly one handler was expected for command of type '").Append(commandType).Append("', but ");
      if (count < 1)
      {
        message.Append("none was found.");
      }
      else
      {
        message.Append(count).Append(" were found.");
      }
      throw new InvalidOperationException(message.ToString());
    }
    return handlers.Single();
  }
}
