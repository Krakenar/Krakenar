using Krakenar.Core.Realms;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class RealmRepository : Repository, IRealmRepository
{
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<RealmId>> _projectors;

  public RealmRepository(KrakenarContext database, IEventStore eventStore, IEnumerable<IProjector<RealmId>> projectors)
    : base(eventStore)
  {
    _database = database;
    _projectors = projectors;
  }

  public async Task<Realm?> LoadAsync(RealmId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Realm>(id.StreamId, cancellationToken);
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
    return await LoadAsync<Realm>(ids.Select(id => id.StreamId), cancellationToken);
  }

  public async Task SaveAsync(Realm realm, CancellationToken cancellationToken)
  {
    await SaveAsync([realm], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Realm> realms, CancellationToken cancellationToken)
  {
    foreach (Realm realm in realms)
    {
      if (realm.HasChanges)
      {
        EventStore.Append(realm.StreamId, realm.Changes);

        foreach (IProjector<RealmId> projector in _projectors)
        {
          await projector.ProjectAsync(realm.Id, realm.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Realm realm in realms)
    {
      realm.ClearChanges();
    }
  }
}
