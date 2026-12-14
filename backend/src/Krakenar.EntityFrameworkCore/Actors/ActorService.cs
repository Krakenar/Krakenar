using Krakenar.Contracts.Actors;
using Krakenar.Core.Actors;

namespace Krakenar.EntityFrameworkCore.Actors;

public interface IActorService
{
  Task<IReadOnlyDictionary<ActorId, ActorDto>> FindAsync(IEnumerable<ActorId> ids, CancellationToken cancellationToken = default);
}

internal sealed class ActorService : IActorService
{
  public async Task<IReadOnlyDictionary<ActorId, ActorDto>> FindAsync(IEnumerable<ActorId> ids, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }
}
