using Krakenar.Core;
using Krakenar.Infrastructure;

namespace Krakenar.EntityFrameworkCore;

internal sealed class EventStore : IEventStore
{
  public void Append(StreamId streamId, IEnumerable<DomainEvent> events)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }

  public async Task<IReadOnlyCollection<DomainEvent>> FetchAsync(StreamId streamId, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }

  public async Task<IReadOnlyDictionary<StreamId, DomainEvent>> FetchAsync(IEnumerable<StreamId> streamIds, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }
}
