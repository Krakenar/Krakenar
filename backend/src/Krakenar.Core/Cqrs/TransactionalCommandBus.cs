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
    await TransactionManager.BeginAsync(cancellationToken);
    try
    {
      TResult result = await base.ExecuteAsync(command, cancellationToken);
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
}
