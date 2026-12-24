using Krakenar.Core;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal interface IProjector<T>
{
  Task ProjectAsync(T id, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken = default);
}
