using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class RealmQuerier : IRealmQuerier
{
  private readonly IActorService _actorService;
  private readonly KrakenarContext _database;

  public RealmQuerier(IActorService actorService, KrakenarContext database)
  {
    _actorService = actorService;
    _database = database;
  }

  public async Task<RealmId?> FindIdAsync(string uniqueSlug, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Realms
      .Where(x => x.UniqueSlug == Slug.Normalize(uniqueSlug))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new RealmId(streamId);
  }

  public async Task<RealmDto> ReadAsync(Realm realm, CancellationToken cancellationToken)
  {
    return await ReadAsync(realm.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The realm entity 'StreamId={realm.Id}' was not found.");
  }
  public async Task<RealmDto?> ReadAsync(RealmId id, CancellationToken cancellationToken)
  {
    RealmEntity? realm = await _database.Realms.AsNoTracking()
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return realm is null ? null : await MapAsync(realm, cancellationToken);
  }
  public async Task<RealmDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    RealmEntity? realm = await _database.Realms.AsNoTracking()
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return realm is null ? null : await MapAsync(realm, cancellationToken);
  }
  public async Task<RealmDto?> ReadAsync(string uniqueSlug, CancellationToken cancellationToken)
  {
    RealmEntity? realm = await _database.Realms.AsNoTracking()
      .SingleOrDefaultAsync(x => x.UniqueSlug == Slug.Normalize(uniqueSlug), cancellationToken);
    return realm is null ? null : await MapAsync(realm, cancellationToken);
  }

  public async Task<ResolvedRealm?> ResolveAsync(string idOrUniqueSlug, CancellationToken cancellationToken)
  {
    RealmEntity? realm = null;

    if (Guid.TryParse(idOrUniqueSlug, out Guid id))
    {
      realm = await _database.Realms.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    realm ??= await _database.Realms.AsNoTracking().SingleOrDefaultAsync(x => x.UniqueSlug == Slug.Normalize(idOrUniqueSlug), cancellationToken);

    if (realm is null)
    {
      return null;
    }

    RealmDto value = await MapAsync(realm, cancellationToken);
    return new ResolvedRealm(value, realm.RealmId, realm.SigningKey);
  }

  public async Task<SearchResults<RealmDto>> SearchAsync(SearchRealmsPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<RealmEntity> query = _database.Realms.AsNoTracking()
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => realm
        => EF.Functions.Like(realm.UniqueSlug, pattern, @"\")
        || EF.Functions.Like(realm.DisplayName, pattern, @"\"));

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<RealmDto>(total);
    }

    IOrderedQueryable<RealmEntity>? ordered = null;
    foreach (SortOption<RealmSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case RealmSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case RealmSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.UniqueSlug) : query.OrderBy(x => x.DisplayName ?? x.UniqueSlug))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.UniqueSlug) : ordered.ThenBy(x => x.DisplayName ?? x.UniqueSlug));
          break;
        case RealmSort.SecretChangedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.SigningKeyChangedOn) : query.OrderBy(x => x.SigningKeyChangedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.SigningKeyChangedOn) : ordered.ThenBy(x => x.SigningKeyChangedOn));
          break;
        case RealmSort.UniqueSlug:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueSlug) : query.OrderBy(x => x.UniqueSlug))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueSlug) : ordered.ThenBy(x => x.UniqueSlug));
          break;
        case RealmSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.UniqueSlug) : ordered.ThenBy(x => x.RealmId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    RealmEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<RealmDto> realms = await MapAsync(entities, cancellationToken);

    return new SearchResults<RealmDto>(realms, total);
  }

  private async Task<RealmDto> MapAsync(RealmEntity realm, CancellationToken cancellationToken)
  {
    return (await MapAsync([realm], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<RealmDto>> MapAsync(IEnumerable<RealmEntity> realms, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = realms.SelectMany(role => role.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return realms.Select(mapper.ToRealm).ToList().AsReadOnly();
  }
}
