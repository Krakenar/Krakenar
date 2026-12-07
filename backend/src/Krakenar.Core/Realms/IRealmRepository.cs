namespace Krakenar.Core.Realms;

public interface IRealmRepository
{
  void Add(Realm realm);
  void Remove(Realm realm);
  void Update(Realm realm);

  Task<Realm?> LoadAsync(Guid id, CancellationToken cancellationToken = default);
}
