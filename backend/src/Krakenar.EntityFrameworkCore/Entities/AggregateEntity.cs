using Krakenar.Core;
using Krakenar.Core.Actors;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal abstract class AggregateEntity
{
  public string StreamId { get; private set; } = string.Empty;
  public long Version { get; private set; }

  public string? CreatedBy { get; private set; }
  public DateTime CreatedOn { get; private set; }

  public string? UpdatedBy { get; private set; }
  public DateTime UpdatedOn { get; private set; }

  protected AggregateEntity()
  {
  }

  protected AggregateEntity(StreamId streamId, DomainEvent @event)
  {
    StreamId = streamId.Value;

    Apply(@event);
  }

  protected void Apply(DomainEvent @event)
  {
    Version = @event.Version;

    if (Version == 1)
    {
      CreatedBy = @event.Subject?.Value ?? @event.Principal?.Value;
      CreatedOn = @event.OccurredOn.AsUniversalTime();
    }

    UpdatedBy = @event.Subject?.Value ?? @event.Principal?.Value;
    UpdatedOn = @event.OccurredOn.AsUniversalTime();
  }

  public virtual IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(capacity: 2);
    if (CreatedBy is not null)
    {
      actorIds.Add(new ActorId(CreatedBy));
    }
    if (UpdatedBy is not null)
    {
      actorIds.Add(new ActorId(UpdatedBy));
    }
    return actorIds;
  }

  public override bool Equals(object? obj) => obj is AggregateEntity aggregate && aggregate.StreamId == StreamId;
  public override int GetHashCode() => StreamId.GetHashCode();
  public override string ToString() => $"{base.ToString()} (StreamId={StreamId})";
}
