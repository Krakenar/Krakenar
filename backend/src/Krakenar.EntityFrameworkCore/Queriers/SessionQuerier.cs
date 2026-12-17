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
    SessionEntity? session = await _database.Sessions.AsNoTracking().AsSplitQuery()
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return session is null ? null : await MapAsync(session, cancellationToken);
  }
  public async Task<SessionDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    SessionEntity? session = await _database.Sessions.AsNoTracking().AsSplitQuery()
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return session is null ? null : await MapAsync(session, cancellationToken);
  }

  public async Task<SearchResults<SessionDto>> SearchAsync(SearchSessionsPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<SessionEntity> query = _database.Sessions.AsNoTracking().AsSplitQuery()
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => session
        => EF.Functions.Like(session.User!.UniqueName, pattern, @"\")
        || EF.Functions.Like(session.User.AddressFormatted, pattern, @"\")
        || EF.Functions.Like(session.User.EmailAddress, pattern, @"\")
        || EF.Functions.Like(session.User.PhoneE164Formatted, pattern, @"\")
        || EF.Functions.Like(session.User.FirstName, pattern, @"\")
        || EF.Functions.Like(session.User.MiddleName, pattern, @"\")
        || EF.Functions.Like(session.User.LastName, pattern, @"\")
        || EF.Functions.Like(session.User.Nickname, pattern, @"\")
        || EF.Functions.Like(session.User.Gender, pattern, @"\")
        || EF.Functions.Like(session.User.Locale, pattern, @"\")
        || EF.Functions.Like(session.User.TimeZone, pattern, @"\"));

    if (payload.UserId.HasValue)
    {
      query = query.Where(x => x.User!.Id == payload.UserId.Value);
    }
    if (payload.IsPersistent.HasValue)
    {
      query = query.Where(x => x.IsPersistent == payload.IsPersistent.Value);
    }
    if (payload.IsActive.HasValue)
    {
      query = query.Where(x => x.IsActive == payload.IsActive.Value);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<SessionDto>(total);
    }

    IOrderedQueryable<SessionEntity>? ordered = null;
    foreach (SortOption<SessionSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case SessionSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case SessionSort.SignedOutOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.SignedOutOn) : query.OrderBy(x => x.SignedOutOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.SignedOutOn) : ordered.ThenBy(x => x.SignedOutOn));
          break;
        case SessionSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.SessionId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    SessionEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<SessionDto> sessions = await MapAsync(entities, cancellationToken);

    return new SearchResults<SessionDto>(sessions, total);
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
