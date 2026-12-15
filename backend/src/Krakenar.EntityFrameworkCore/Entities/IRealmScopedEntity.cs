namespace Krakenar.EntityFrameworkCore.Entities;

internal interface IRealmScopedEntity
{
  RealmEntity? Realm { get; }
  int? RealmId { get; }
}
