using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Events;

internal interface IOutboxProcessor
{
  Task PublishAsync(long eventId, CancellationToken cancellationToken = default);
}

internal sealed class OutboxProcessor : IOutboxProcessor
{
  private readonly KrakenarContext _database;
  private readonly IEventBus _eventBus;
  private readonly IEventSerializer _eventSerializer;

  public OutboxProcessor(KrakenarContext database, IEventBus eventBus, IEventSerializer eventSerializer)
  {
    _database = database;
    _eventBus = eventBus;
    _eventSerializer = eventSerializer;
  }

  public async Task PublishAsync(long eventId, CancellationToken cancellationToken)
  {
    DateTime timestamp = DateTime.UtcNow;

    OutboxEntity? outbox = await _database.Outbox
      .Include(x => x.Event)
      .SingleOrDefaultAsync(x => x.EventId == eventId, cancellationToken);
    if (outbox is null || outbox.PublishedOn.HasValue
      || !outbox.NextAttemptOn.HasValue || outbox.NextAttemptOn.Value > timestamp
      || (outbox.ExpiresOn.HasValue && outbox.ExpiresOn.Value <= timestamp))
    {
      return;
    }
    if (outbox.Event is null)
    {
      throw new InvalidOperationException("The event is required.");
    }

    Exception? error = null;
    try
    {
      DomainEvent @event = _eventSerializer.Deserialize(outbox.Event.Type, outbox.Event.Data);
      await _eventBus.PublishAsync(@event, cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception exception)
    {
      error = exception;
    }

    if (error is null)
    {
      outbox.Succeed(timestamp);
    }
    else
    {
      DateTime nextAttemptOn = default; // TODO(fpion): calculate
      string error2 = ""; // TODO(fpion): serialize
      outbox.Fail(nextAttemptOn, error2);
    }

    await _database.SaveChangesAsync(cancellationToken);
  }
}
