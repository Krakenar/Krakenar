namespace Krakenar.Core.Realms;

public interface IRealmRepository
{
  Task<Realm?> LoadAsync(RealmId id, CancellationToken cancellationToken = default);

  Task SaveAsync(Realm realm, CancellationToken cancellationToken = default);
}
