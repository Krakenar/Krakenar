using Krakenar.Core;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Krakenar.EntityFrameworkCore.Events;

internal sealed class OutboxWorker : IOutboxWorker
{
  private const int BatchSize = 100;

  private readonly KrakenarContext _database;
  private readonly ILogger<OutboxWorker> _logger;
  private readonly IServiceScopeFactory _serviceScopeFactory;

  public OutboxWorker(KrakenarContext database, ILogger<OutboxWorker> logger, IServiceScopeFactory serviceScopeFactory)
  {
    _database = database;
    _logger = logger;
    _serviceScopeFactory = serviceScopeFactory;
  }

  public async Task PublishAsync(CancellationToken cancellationToken)
  {
    DateTime timestamp = DateTime.UtcNow;
    long[] eventIds = await _database.Outbox
      .Where(x => !x.PublishedOn.HasValue
        && x.NextAttemptOn.HasValue && x.NextAttemptOn.Value <= timestamp
        && (!x.ExpiresOn.HasValue || x.ExpiresOn.Value > timestamp))
      .OrderBy(x => x.NextAttemptOn).ThenBy(x => x.EventId)
      .Take(BatchSize)
      .Select(x => x.EventId)
      .ToArrayAsync(cancellationToken);

    foreach (long eventId in eventIds)
    {
      cancellationToken.ThrowIfCancellationRequested();

      try
      {
        using IServiceScope scope = _serviceScopeFactory.CreateScope();
        IOutboxProcessor processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
        await processor.PublishAsync(eventId, cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception exception)
      {
        KrakenarActivity.Fail(Activity.Current, exception);
        _logger.LogError(exception, "An exception occurred while publishing outbox event 'Id={EventId}'.", eventId);
      }
    }
  }
}
