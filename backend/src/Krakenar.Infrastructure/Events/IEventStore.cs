using Krakenar.Core;

namespace Krakenar.Infrastructure.Events;

public interface IEventStore
{
  void Append(StreamId streamId, IEnumerable<DomainEvent> events);

  Task<IReadOnlyCollection<DomainEvent>> FetchAsync(StreamId streamId, CancellationToken cancellationToken = default);
  Task<IReadOnlyDictionary<StreamId, IReadOnlyCollection<DomainEvent>>> FetchAsync(IEnumerable<StreamId> streamIds, CancellationToken cancellationToken = default);
}
