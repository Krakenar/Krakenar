using Krakenar.Core.Realms.Events;

namespace Krakenar.Core.Realms;

public interface IRealmManager
{
  Task SaveAsync(Realm realm, CancellationToken cancellationToken = default);
}

public class RealmManager : IRealmManager
{
  protected virtual IRealmQuerier RealmQuerier { get; }
  protected virtual IRealmRepository RealmRepository { get; }

  public RealmManager(IRealmQuerier realmQuerier, IRealmRepository realmRepository)
  {
    RealmQuerier = realmQuerier;
    RealmRepository = realmRepository;
  }

  public async Task SaveAsync(Realm realm, CancellationToken cancellationToken)
  {
    if (realm.Changes.Any(change => change is RealmCreated || change is RealmUniqueSlugChanged))
    {
      RealmId? conflictId = await RealmQuerier.FindIdAsync(realm.UniqueSlug.Value, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, realm.Id))
      {
        throw new UniqueSlugAlreadyUsedException(realm, conflictId);
      }
    }

    await RealmRepository.SaveAsync(realm, cancellationToken);
  }
}
