using Krakenar.Core;
using Microsoft.EntityFrameworkCore.Storage;

namespace Krakenar.EntityFrameworkCore;

internal sealed class TransactionManager : IAsyncDisposable, ITransactionManager
{
  private readonly KrakenarContext _krakenar;
  private IDbContextTransaction? _transaction = null;

  public TransactionManager(KrakenarContext context)
  {
    _krakenar = context;
  }

  public async ValueTask DisposeAsync()
  {
    if (_transaction is not null)
    {
      IDbContextTransaction transaction = _transaction;
      _transaction = null;
      await transaction.DisposeAsync();
    }
  }

  public async Task BeginAsync(CancellationToken cancellationToken)
  {
    if (_transaction is not null)
    {
      throw new InvalidOperationException("A transaction is already active.");
    }

    _transaction = await _krakenar.Database.BeginTransactionAsync(cancellationToken);
  }

  public async Task CommitAsync(CancellationToken cancellationToken)
  {
    if (_transaction is null)
    {
      throw new InvalidOperationException("No transaction is active.");
    }

    await _transaction.CommitAsync(cancellationToken);
    await DisposeAsync();
  }

  public async Task RollbackAsync(CancellationToken cancellationToken)
  {
    if (_transaction is not null)
    {
      try
      {
        await _transaction.RollbackAsync(cancellationToken);
      }
      finally
      {
        await DisposeAsync();
      }
    }
  }
}
