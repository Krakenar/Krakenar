using Krakenar.Core.Actors;
using Logitar;

namespace Krakenar.Core;

public abstract class AggregateRoot
{
  public StreamId Id { get; private set; } = StreamId.NewId();
  public long Version { get; private set; }
  public bool IsDeleted { get; private set; }

  public ActorId? CreatedBy { get; private set; }
  public DateTime CreatedOn { get; private set; }

  public ActorId? UpdatedBy { get; private set; }
  public DateTime UpdatedOn { get; private set; }

  private readonly List<DomainEvent> _changes = [];
  public bool HasChanges => _changes.Count > 0;
  public IReadOnlyCollection<DomainEvent> Changes => _changes.AsReadOnly();
  public void ClearChanges()
  {
    _changes.Clear();
  }

  protected AggregateRoot()
  {
  }

  protected AggregateRoot(StreamId id)
  {
    Id = id;
  }

  public void LoadFromChanges(StreamId id, IEnumerable<DomainEvent> changes)
  {
    if (Version > 0)
    {
      throw new InvalidOperationException("An aggregate cannot be loaded once changes have been applied to it.");
    }
    if (!changes.Any())
    {
      throw new ArgumentException("At least one change is required.", nameof(changes));
    }

    Id = id;

    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      Apply(change);
    }
  }

  protected void Raise(DomainEvent change, DateTime? occurredOn = null, ActingParty? party = null)
  {
    _changes.Add(change);
    SetMetadata(change, occurredOn, party);
    Apply(change);
  }

  private void SetMetadata(DomainEvent change, DateTime? occurredOn, ActingParty? party)
  {
    change.Version = Version + 1;

    if (occurredOn.HasValue)
    {
      change.OccurredOn = occurredOn.Value.AsUniversalTime();
    }
    else
    {
      change.OccurredOn = change.OccurredOn.AsUniversalTime();
    }

    if (party is not null)
    {
      change.Principal = party.Principal;
      change.Subject = party.Subject;
    }
  }

  private void Apply(DomainEvent change)
  {
    long expectedVersion = Version + 1;
    if (change.Version != expectedVersion)
    {
      throw new ArgumentException($"The event version '{change.Version}' was not expected ({expectedVersion}).", nameof(change));
    }

    Version = change.Version;
    if (change is IDeleteEvent)
    {
      IsDeleted = true;
    }

    change.OccurredOn = change.OccurredOn.AsUniversalTime();

    if (Version == 1)
    {
      CreatedBy = change.Subject is null ? change.Principal : new ActorId(change.Subject);
      CreatedOn = change.OccurredOn;
    }

    UpdatedBy = change.Subject is null ? change.Principal : new ActorId(change.Subject);
    UpdatedOn = change.OccurredOn;

    Dispatch(change);
  }

  protected virtual void Dispatch(DomainEvent change)
  {
    MethodInfo? handle = GetType().GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic, Type.DefaultBinder, [change.GetType()], modifiers: []);
    handle?.Invoke(this, [change]);
  }

  public override bool Equals(object? obj) => obj is AggregateRoot aggregate && Equals(aggregate.Id, Id);
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{base.ToString()} (Id={Id})";
}
