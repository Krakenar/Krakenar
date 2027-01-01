using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class OutboxEntity
{
  public EventEntity? Event { get; private set; }
  public long EventId { get; private set; }

  public DateTime? PublishedOn { get; private set; }

  public int Attempts { get; private set; }
  public DateTime? NextAttemptOn { get; private set; }
  public DateTime? ExpiresOn { get; private set; }

  public string? Error { get; private set; }

  public string? TraceParent { get; private set; }
  public string? TraceState { get; private set; }

  public OutboxEntity(EventEntity @event, DateTime? expiresOn = null)
  {
    Event = @event;
    EventId = @event.EventId;

    NextAttemptOn = @event.OccurredOn.AsUniversalTime();
    ExpiresOn = expiresOn?.AsUniversalTime();

    Activity? current = Activity.Current;
    if (current is not null && current.IdFormat == ActivityIdFormat.W3C && !string.IsNullOrWhiteSpace(current.Id))
    {
      TraceParent = current.Id;
      TraceState = current.TraceStateString;
    }
  }

  private OutboxEntity()
  {
  }

  public void Fail(DateTime? nextAttemptOn = null, string? error = null)
  {
    Attempts++;
    NextAttemptOn = nextAttemptOn?.AsUniversalTime();

    Error = error;
  }

  public void Succeed(DateTime? timestamp = null)
  {
    PublishedOn = timestamp?.AsUniversalTime() ?? DateTime.UtcNow;

    Attempts++;
    NextAttemptOn = null;

    Error = null;
  }

  public override bool Equals(object? obj) => obj is OutboxEntity entity && entity.EventId == EventId;
  public override int GetHashCode() => EventId.GetHashCode();
  public override string ToString() => $"{base.ToString()} (EventId={EventId})";
}
