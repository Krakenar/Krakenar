using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Events;
using Logitar;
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
  private readonly OutboxSettings _settings;

  public OutboxProcessor(
    KrakenarContext database,
    IEventBus eventBus,
    IEventSerializer eventSerializer,
    OutboxSettings settings)
  {
    _database = database;
    _eventBus = eventBus;
    _eventSerializer = eventSerializer;
    _settings = settings;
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

    Exception? failure = null;
    try
    {
      DomainEvent @event = _eventSerializer.Deserialize(outbox.Event.Type, outbox.Event.Data);
      ActivityContext? linkedContext = TryGetLinkedContext(outbox);
      await _eventBus.PublishAsync(
        @event,
        outbox.Event.EventId,
        outbox.Event.Id,
        linkedContext,
        cancellationToken);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception exception)
    {
      failure = exception;
      KrakenarActivity.Fail(Activity.Current, exception);
    }

    timestamp = DateTime.Now;
    if (failure is null)
    {
      outbox.Succeed(timestamp);
    }
    else
    {
      int attempt = outbox.Attempts + 1;
      TimeSpan? delay = CalculateRetryDelay(attempt);
      DateTime? nextAttemptOn = delay.HasValue ? timestamp.Add(delay.Value) : null;
      if (nextAttemptOn?.AsUniversalTime() >= outbox.ExpiresOn?.AsUniversalTime())
      {
        nextAttemptOn = null;
      }
      string error = ToError(failure);
      outbox.Fail(nextAttemptOn, error);
    }

    await _database.SaveChangesAsync(cancellationToken);
  }

  private TimeSpan? CalculateRetryDelay(int attempt)
  {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attempt);

    RetrySettings retry = _settings.Retry;
    if (attempt >= retry.MaximumAttempts)
    {
      return null;
    }

    double? delay = retry.Algorithm switch
    {
      RetryAlgorithm.Exponential => Math.Pow(retry.ExponentialBase, attempt - 1) * retry.Delay,
      RetryAlgorithm.Fixed => retry.Delay,
      RetryAlgorithm.Linear => (double)attempt * retry.Delay,
      RetryAlgorithm.None => null,
      RetryAlgorithm.Random => Random.Shared.NextInt64((long)retry.Delay - retry.RandomVariation, (long)retry.Delay + retry.RandomVariation + 1),
      _ => throw new NotSupportedException($"The retry algorithm '{retry.Algorithm}' is not supported."),
    };
    if (delay.HasValue && retry.MaximumDelay.HasValue)
    {
      delay = Math.Min(delay.Value, retry.MaximumDelay.Value);
    }
    return (delay.HasValue && double.IsFinite(delay.Value) && delay.Value < TimeSpan.MaxValue.TotalMilliseconds)
      ? TimeSpan.FromMilliseconds(delay.Value)
      : null;
  }

  private static ActivityContext? TryGetLinkedContext(OutboxEntity @event)
  {
    if (string.IsNullOrWhiteSpace(@event.TraceParent))
    {
      return null;
    }

    return ActivityContext.TryParse(@event.TraceParent, @event.TraceState, out ActivityContext context) ? context : null;
  }

  private static string ToError(Exception exception)
  {
    ErrorDto error = new(exception.GetErrorCode(), exception.Message);
    foreach (DictionaryEntry data in exception.Data)
    {
      try
      {
        string key = data.Key is string dataKey ? dataKey : JsonSerializer.Serialize(data.Key);
        if (!string.IsNullOrWhiteSpace(key))
        {
          error.Data[key] = JsonSerializer.SerializeToElement(data.Value);
        }
      }
      catch (Exception)
      {
      }
    }
    return JsonSerializer.Serialize(error);
  }
}
