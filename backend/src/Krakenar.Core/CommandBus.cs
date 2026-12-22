using FluentValidation;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Logitar.CQRS;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core;

public class CommandBus : Logitar.CQRS.CommandBus
{
  protected virtual ITransactionManager TransactionManager { get; }

  public CommandBus(IServiceProvider serviceProvider) : base(serviceProvider)
  {
    TransactionManager = serviceProvider.GetRequiredService<ITransactionManager>();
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

  protected override bool ShouldRetry<TResult>(ICommand<TResult> command, Exception exception)
    => exception is not ConflictException
    && exception is not DomainException
    && exception is not NotFoundException
    && exception is not PermissionDeniedException
    && exception is not UnauthorizedException
    && exception is not ValidationException;
}
