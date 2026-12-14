using Krakenar.Contracts.Actors;
using Krakenar.Core.Actors;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Actors;

internal sealed class ActorService : IActorService
{
  private readonly KrakenarContext _database;

  public ActorService(KrakenarContext database)
  {
    _database = database;
  }

  public async Task<IReadOnlyDictionary<ActorId, ActorDto>> FindAsync(IEnumerable<ActorId> ids, CancellationToken cancellationToken)
  {
    HashSet<string> keys = ids.Select(id => id.Value).ToHashSet();
    ActorEntity[] actors = await _database.Actors.AsNoTracking()
      .Include(x => x.Realm)
      .Where(x => keys.Contains(x.Key))
      .ToArrayAsync(cancellationToken);
    return actors.ToDictionary(x => new ActorId(x.Key), Mapper.ToActor).AsReadOnly();
  }
}
