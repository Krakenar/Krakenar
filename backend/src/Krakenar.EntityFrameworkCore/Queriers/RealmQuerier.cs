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

  public async Task<SearchResults<RealmDto>> SearchAsync(SearchRealmsPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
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
