using Krakenar.Core.Actors;
using Logitar;

namespace Krakenar.Core;

public abstract class AggregateRoot
{
  private readonly List<HistoryEvent> _history = [];
  public bool HasChanges => _history.Count > 0;
  public IReadOnlyCollection<HistoryEvent> Changes => _history.AsReadOnly();
  public virtual void ClearChanges() => _history.Clear();

  public abstract string EntityId { get; protected set; }
  public abstract long Version { get; protected set; }

  public abstract string? CreatedBy { get; protected set; }
  public abstract DateTime CreatedOn { get; protected set; }

  public abstract string? UpdatedBy { get; protected set; }
  public abstract DateTime UpdatedOn { get; protected set; }

  protected virtual void Record(HistoryEvent @event, DateTime? occurredOn = null, ActingParty? party = null)
  {
    @event.EntityId = EntityId;
    @event.Version = Version + 1;

    if (occurredOn.HasValue)
    {
      @event.OccurredOn = occurredOn.Value;
    }
    if (party is not null)
    {
      @event.Principal = party.Principal.GetActorId();
      @event.Subject = party.Subject?.GetActorId();
    }

    _history.Add(@event);

    if (Version < 1)
    {
      CreatedBy = @event.Subject ?? @event.Principal;
      CreatedOn = @event.OccurredOn.AsUniversalTime();
    }

    Version = @event.Version;

    UpdatedBy = @event.Subject ?? @event.Principal;
    UpdatedOn = @event.OccurredOn.AsUniversalTime();
  }

  public override bool Equals(object? obj) => obj is AggregateRoot aggregate && aggregate.EntityId == EntityId;
  public override int GetHashCode() => EntityId.GetHashCode();
  public override string ToString() => $"{base.ToString()} (EntityId={EntityId})";
}
