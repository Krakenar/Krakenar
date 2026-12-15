using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Sessions;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class SessionQuerier : ISessionQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public SessionQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<SessionDto> ReadAsync(Session session, CancellationToken cancellationToken)
  {
    return await ReadAsync(session.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The session entity 'StreamId={session.Id}' was not found.");
  }
  public async Task<SessionDto?> ReadAsync(SessionId id, CancellationToken cancellationToken)
  {
    SessionEntity? session = await _database.Sessions.AsNoTracking()
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return session is null ? null : await MapAsync(session, cancellationToken);
  }
  public async Task<SessionDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    SessionEntity? session = await _database.Sessions.AsNoTracking()
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return session is null ? null : await MapAsync(session, cancellationToken);
  }

  public async Task<SearchResults<SessionDto>> SearchAsync(SearchSessionsPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): search
  }

  private async Task<SessionDto> MapAsync(SessionEntity session, CancellationToken cancellationToken)
  {
    return (await MapAsync([session], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<SessionDto>> MapAsync(IEnumerable<SessionEntity> sessions, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = sessions.SelectMany(session => session.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return sessions.Select(mapper.ToSession).ToList().AsReadOnly();
  }
}
