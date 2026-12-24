using Krakenar.Core;
using Krakenar.Infrastructure.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class EventEntity
{
  public long EventId { get; private set; }
  public Guid Id { get; private set; }

  public string StreamId { get; private set; } = string.Empty;
  public long Version { get; private set; }

  public DateTime OccurredOn { get; private set; }
  public string? Principal { get; private set; }
  public string? Subject { get; private set; }

  public string Type { get; private set; } = string.Empty;
  public string Data { get; private set; } = string.Empty;

  public OutboxEntity? Outbox { get; private set; }

  public EventEntity(StreamId streamId, DomainEvent @event, IEventSerializer serializer, Guid? id = null)
  {
    Id = id ?? Guid.NewGuid();

    StreamId = streamId.Value;
    Version = @event.Version;

    OccurredOn = @event.OccurredOn.AsUniversalTime();
    Principal = @event.Principal?.Value;
    Subject = @event.Subject?.Value;

    Type = @event.GetType().GetNamespaceQualifiedName();
    Data = serializer.Serialize(@event);
  }

  private EventEntity()
  {
  }

  public override bool Equals(object? obj) => obj is EventEntity @event && @event.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{Type} | {base.ToString()} (Id={Id})";
}
