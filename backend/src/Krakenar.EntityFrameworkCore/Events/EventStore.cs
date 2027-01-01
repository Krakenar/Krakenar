using Krakenar.Core;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Events;

internal sealed class EventStore : IEventStore
{
  private readonly KrakenarContext _database;
  private readonly IEventSerializer _serializer;
  private readonly OutboxSettings _settings;

  public EventStore(KrakenarContext database, IEventSerializer serializer, OutboxSettings settings)
  {
    _database = database;
    _serializer = serializer;
    _settings = settings;
  }

  public void Append(StreamId streamId, IEnumerable<DomainEvent> events)
  {
    foreach (DomainEvent change in events.OrderBy(@event => @event.Version))
    {
      EventEntity @event = new(streamId, change, _serializer);
      _database.Events.Add(@event);

      DateTime? expiresOn = _settings.TimeToLive.HasValue ? DateTime.UtcNow.Add(_settings.TimeToLive.Value) : null;
      _database.Outbox.Add(new OutboxEntity(@event, expiresOn));
    }
  }

  public async Task<IReadOnlyCollection<DomainEvent>> FetchAsync(StreamId streamId, CancellationToken cancellationToken)
  {
    EventEntity[] stream = await _database.Events.AsNoTracking()
      .Where(x => x.StreamId == streamId.Value)
      .OrderBy(x => x.Version)
      .ToArrayAsync(cancellationToken);
    return stream.Select(@event => _serializer.Deserialize(@event.Type, @event.Data)).ToList().AsReadOnly();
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
      stream.Add(_serializer.Deserialize(@event.Type, @event.Data));
    }
    return streams.ToDictionary(x => new StreamId(x.Key), x => (IReadOnlyCollection<DomainEvent>)x.Value.AsReadOnly()).AsReadOnly();
  }
}
