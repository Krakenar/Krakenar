using Krakenar.Core.Realms;
using Krakenar.EntityFrameworkCore.Entities;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal static class QueryingExtensions
{
  public static IQueryable<T> WhereRealm<T>(this IQueryable<T> query, RealmId? realmId) where T : IRealmScopedEntity
  {
    return realmId is null ? query.Where(x => x.RealmId == null) : query.Where(x => x.Realm!.Id == realmId.ToGuid());
  }
}
