using Krakenar.Contracts.Actors;
using Krakenar.Core.Actors;

namespace Krakenar.Infrastructure.Actors;

public interface IActorService
{
  Task<IReadOnlyDictionary<ActorId, ActorDto>> FindAsync(IEnumerable<ActorId> ids, CancellationToken cancellationToken = default);
}
