using Krakenar.Core.Passwords;

namespace Krakenar.Core.Cqrs;

public class TransactionalCommandBus : CommandBus
{
  protected virtual ITransactionManager TransactionManager { get; }

  public TransactionalCommandBus(IServiceProvider serviceProvider, ITransactionManager transactionManager) : base(serviceProvider)
  {
    TransactionManager = transactionManager;
  }

  public override async Task<TResult> ExecuteAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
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
      await TransactionManager.BeginAsync(cancellationToken);
      try
      {
        TResult result = await base.ExecuteHandlerAsync(command, cancellationToken);
        await TransactionManager.CommitAsync(cancellationToken);
        return result;
      }
      catch (Exception exception)
      {
        if (exception is IncorrectOneTimePasswordException)
        {
          await TransactionManager.CommitAsync(cancellationToken);
        }
        else
        {
          await TransactionManager.RollbackAsync(cancellationToken);
        }
        throw;
      }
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
}
