using Krakenar.Contracts.Actors;
using Krakenar.Core.Actors;

namespace Krakenar.EntityFrameworkCore.Actors;

public interface IActorService
{
  Task<IReadOnlyDictionary<ActorId, ActorDto>> FindAsync(IEnumerable<ActorId> ids, CancellationToken cancellationToken = default);
}

internal sealed class ActorService : IActorService
{
  private readonly KrakenarContext _database;

  public ActorService(KrakenarContext database)
  {
    _database = database;
  }

  public async Task<IReadOnlyDictionary<ActorId, ActorDto>> FindAsync(IEnumerable<ActorId> ids, CancellationToken cancellationToken)
  {
    int capacity = ids.Count();
    Dictionary<ActorId, ActorDto> actors = new(capacity);

    HashSet<string> apiKeyIds = new(capacity);
    HashSet<string> userIds = new(capacity);
    foreach (ActorId id in ids)
    {
      switch (id.Type)
      {
        case ActorType.ApiKey:
          apiKeyIds.Add(id.Value);
          break;
        case ActorType.System:
          // NOTE(fpion): nothing to fetch.
          break;
        case ActorType.User:
          userIds.Add(id.Value);
          break;
        default:
          throw new NotSupportedException($"The actor type '{id.Type}' is not supported.");
      }
    }

    if (apiKeyIds.Count > 0)
    {
      // TODO(fpion): implement
    }

    if (userIds.Count > 0)
    {
      // TODO(fpion): implement
    }

    return actors.AsReadOnly();
  }
}
