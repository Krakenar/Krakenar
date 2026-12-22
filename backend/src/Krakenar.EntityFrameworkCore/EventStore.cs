using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore;

internal sealed class EventStore : IEventStore
{
  private readonly KrakenarContext _database;
  private readonly IEventSerializer _serializer;

  public EventStore(KrakenarContext database, IEventSerializer serializer)
  {
    _database = database;
    _serializer = serializer;
  }

  public void Append(StreamId streamId, IEnumerable<DomainEvent> events)
  {
    foreach (DomainEvent change in events.OrderBy(@event => @event.Version))
    {
      EventEntity @event = new(streamId, change, _serializer);
      _database.Events.Add(@event);
      _database.Outbox.Add(new OutboxEntity(@event));
    }
  }

  public async Task<IReadOnlyCollection<DomainEvent>> FetchAsync(StreamId streamId, CancellationToken cancellationToken)
  {
    EventEntity[] stream = await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId.Value)
      .OrderBy(x => x.Version)
      .ToArrayAsync(cancellationToken);
    return stream.Select(Deserialize).ToList().AsReadOnly();
  }

  public async Task<IReadOnlyDictionary<StreamId, IReadOnlyCollection<DomainEvent>>> FetchAsync(IEnumerable<StreamId> streamIds, CancellationToken cancellationToken)
  {
    HashSet<string> streamIdValues = streamIds.Select(id => id.Value).ToHashSet();
    EventEntity[] events = await _database.Events.AsNoTracking()
      .Where(x => streamIdValues.Contains(x.StreamId))
      .OrderBy(x => x.Version)
      .ToArrayAsync(cancellationToken);

    Dictionary<string, List<DomainEvent>> streams = new(capacity: streamIdValues.Count);
    foreach (EventEntity @event in events)
    {
      if (!streams.TryGetValue(@event.StreamId, out List<DomainEvent>? stream))
      {
        stream = [];
        streams[@event.StreamId] = stream;
      }
      stream.Add(Deserialize(@event));
    }
    return streams.ToDictionary(x => new StreamId(x.Key), x => (IReadOnlyCollection<DomainEvent>)x.Value.AsReadOnly()).AsReadOnly();
  }

  private DomainEvent Deserialize(EventEntity @event)
  {
    Type type = Type.GetType(@event.Type) ?? throw new ArgumentException($"The event type '{@event.Type}' was not found.", nameof(@event));
    return _serializer.Deserialize(type, @event.Data);
  }
}
