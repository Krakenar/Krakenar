using Krakenar.Core;
using Krakenar.Infrastructure;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal abstract class Repository
{
  protected virtual IEventStore EventStore { get; }

  protected Repository(IEventStore eventStore)
  {
    EventStore = eventStore;
  }

  protected virtual void Save(AggregateRoot aggregate)
  {
    Save([aggregate]);
  }
  protected virtual void Save(IEnumerable<AggregateRoot> aggregates)
  {
    foreach (AggregateRoot aggregate in aggregates)
    {
      if (aggregate.HasChanges)
      {
        EventStore.Append(aggregate.Id, aggregate.Changes);
        aggregate.ClearChanges();
      }
    }
  }
}
