using Krakenar.Core;

namespace Krakenar.EntityFrameworkCore.Projectors;

public interface IProjector<T>
{
  Task ProjectAsync(T id, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken = default);
}
