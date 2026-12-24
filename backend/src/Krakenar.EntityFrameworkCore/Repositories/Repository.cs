using Krakenar.Core;
using Krakenar.Infrastructure.Events;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal abstract class Repository
{
  protected virtual IEventStore EventStore { get; }

  protected Repository(IEventStore eventStore)
  {
    EventStore = eventStore;
  }

  protected virtual T? LoadFromChanges<T>(StreamId id, IEnumerable<DomainEvent> changes) where T : AggregateRoot, new()
  {
    if (!changes.Any())
    {
      return null;
    }

    T aggregate = new();
    aggregate.LoadFromChanges(id, changes);
    return aggregate;
  }

  protected virtual async Task<T?> LoadAsync<T>(StreamId id, CancellationToken cancellationToken) where T : AggregateRoot, new()
  {
    IReadOnlyCollection<DomainEvent> stream = await EventStore.FetchAsync(id, cancellationToken);
    return LoadFromChanges<T>(id, stream);
  }

  protected virtual async Task<IReadOnlyCollection<T>> LoadAsync<T>(IEnumerable<StreamId> ids, CancellationToken cancellationToken) where T : AggregateRoot, new()
  {
    IReadOnlyDictionary<StreamId, IReadOnlyCollection<DomainEvent>> streams = await EventStore.FetchAsync(ids, cancellationToken);

    List<T> aggregates = new(capacity: streams.Count);
    foreach (KeyValuePair<StreamId, IReadOnlyCollection<DomainEvent>> stream in streams)
    {
      T? aggregate = LoadFromChanges<T>(stream.Key, stream.Value);
      if (aggregate is not null)
      {
        aggregates.Add(aggregate);
      }
    }
    return aggregates.AsReadOnly();
  }
}
