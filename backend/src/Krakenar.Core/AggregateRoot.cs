using Krakenar.Core.Actors;
using Logitar;

namespace Krakenar.Core;

public abstract class AggregateRoot
{
  private readonly List<DomainEvent> _changes = [];
  public bool HasChanges => _changes.Count > 0;
  public IReadOnlyCollection<DomainEvent> Changes => _changes.AsReadOnly();
  public void ClearChanges() => _changes.Clear();

  public abstract string StreamId { get; protected set; }
  public abstract long Version { get; protected set; }

  public abstract string? CreatedBy { get; protected set; }
  public abstract DateTime CreatedOn { get; protected set; }

  public abstract string? UpdatedBy { get; protected set; }
  public abstract DateTime UpdatedOn { get; protected set; }

  protected void Apply(DomainEvent change, DateTime? occurredOn = null, ActingParty? party = null)
  {
    change.StreamId = StreamId;
    change.Version = Version + 1;

    if (occurredOn.HasValue)
    {
      change.OccurredOn = occurredOn.Value;
    }
    if (party is not null)
    {
      change.Principal = party.Principal.GetActorId();
      change.Subject = party.Subject?.GetActorId();
    }

    _changes.Add(change);

    if (Version < 1)
    {
      CreatedBy = change.Subject ?? change.Principal;
      CreatedOn = change.OccurredOn.AsUniversalTime();
    }

    Version = change.Version;

    UpdatedBy = change.Subject ?? change.Principal;
    UpdatedOn = change.OccurredOn.AsUniversalTime();
  }

  public override bool Equals(object? obj) => obj is AggregateRoot aggregate && aggregate.StreamId == StreamId;
  public override int GetHashCode() => StreamId.GetHashCode();
  public override string ToString() => $"{base.ToString()} (StreamId={StreamId})";
}
