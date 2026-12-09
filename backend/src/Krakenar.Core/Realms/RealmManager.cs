using Krakenar.Core.Realms.Events;

namespace Krakenar.Core.Realms;

public interface IRealmManager
{
  Task EnsureUniqueAsync(Realm realm, CancellationToken cancellationToken = default);
}

public class RealmManager : IRealmManager
{
  protected virtual IRealmQuerier RealmQuerier { get; }

  public RealmManager(IRealmQuerier realmQuerier)
  {
    RealmQuerier = realmQuerier;
  }

  public async Task EnsureUniqueAsync(Realm realm, CancellationToken cancellationToken)
  {
    string? uniqueSlug = null;
    foreach (HistoryEvent change in realm.Changes)
    {
      if (change is RealmCreated created)
      {
        uniqueSlug = created.UniqueSlug;
      }
      else if (change is RealmUniqueSlugChanged changed)
      {
        uniqueSlug = changed.UniqueSlug.New;
      }
    }

    if (uniqueSlug is not null)
    {
      Guid? id = await RealmQuerier.FindIdAsync(uniqueSlug, cancellationToken);
      if (id.HasValue && id.Value != realm.Id)
      {
        throw new UniqueSlugAlreadyUsedException(realm.Id, id.Value, uniqueSlug, nameof(Realm.UniqueSlug));
      }
    }
  }
}
