using Krakenar.Contracts.Realms;

namespace Krakenar.Core.Realms;

public interface IRealmQuerier
{
  Task<RealmDto> ReadAsync(Realm realm, CancellationToken cancellationToken = default);
  Task<RealmDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<RealmDto?> ReadAsync(string uniqueSlug, CancellationToken cancellationToken = default);
}
