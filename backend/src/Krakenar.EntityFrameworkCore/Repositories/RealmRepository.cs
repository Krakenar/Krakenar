using Krakenar.Core;
using Krakenar.Core.Realms;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class RealmRepository : Repository, IRealmRepository
{
  private readonly KrakenarContext _database;

  public RealmRepository(KrakenarContext database, IEventStore eventStore) : base(eventStore)
  {
    _database = database;
  }

  public async Task<Realm?> LoadAsync(RealmId id, CancellationToken cancellationToken)
  {
    #region TODO(fpion): refactor
    IReadOnlyCollection<DomainEvent> stream = await EventStore.FetchAsync(id.StreamId, cancellationToken);
    if (stream.Count < 1)
    {
      return null;
    }

    throw new NotImplementedException(); // TODO(fpion): load from changes
    #endregion
  }
  public async Task<Realm?> LoadAsync(string uniqueSlug, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Realms
      .Where(x => x.UniqueSlug == Slug.Normalize(uniqueSlug))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new RealmId(streamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<Realm>> LoadAsync(IEnumerable<RealmId> ids, CancellationToken cancellationToken)
  {
    #region TODO(fpion): refactor
    IReadOnlyDictionary<StreamId, IReadOnlyCollection<DomainEvent>> streams = await EventStore.FetchAsync(ids.Select(id => id.StreamId), cancellationToken);

    List<Realm> realms = new(capacity: streams.Count);
    foreach (KeyValuePair<StreamId, IReadOnlyCollection<DomainEvent>> stream in streams)
    {
      // TODO(fpion): load from changes
    }
    return realms.AsReadOnly();
    #endregion
  }

  public async Task SaveAsync(Realm realm, CancellationToken cancellationToken)
  {
    await SaveAsync([realm], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Realm> realms, CancellationToken cancellationToken)
  {
    Save(realms);

    // TODO(fpion): project before Save?

    await _database.SaveChangesAsync(cancellationToken);
  }
}
