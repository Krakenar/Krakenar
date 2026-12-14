using Krakenar.Core.Realms;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class RealmRepository : IRealmRepository
{
  private readonly KrakenarContext _database;
  private readonly IEventStore _eventStore;

  public RealmRepository(KrakenarContext database, IEventStore eventStore)
  {
    _database = database;
    _eventStore = eventStore;
  }

  public Task<Realm?> LoadAsync(RealmId id, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }
  public async Task<Realm?> LoadAsync(string uniqueSlug, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Realms
      .Where(x => x.UniqueSlug == Slug.Normalize(uniqueSlug))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new RealmId(streamId), cancellationToken);
  }
  public Task<IReadOnlyCollection<Realm>> LoadAsync(IEnumerable<RealmId> ids, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }

  public async Task SaveAsync(Realm realm, CancellationToken cancellationToken)
  {
    await SaveAsync([realm], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Realm> realms, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }
}
