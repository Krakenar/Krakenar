using Krakenar.Core.Realms;
using Logitar;

namespace Krakenar.Core;

public interface IEntityProvider
{
  Entity GetEntity();
}

public class Entity
{
  public const char ResourceSeparator = ':';
  public const char ScopeSeparator = '|';

  public Guid? RealmId { get; }
  public string Type { get; }
  public Guid Id { get; }

  public Entity(string type, Guid id, Guid? realmId = null)
  {
    RealmId = realmId;
    Type = type;
    Id = id;
  }

  public override bool Equals(object? obj) => obj is Entity resource && resource.RealmId == RealmId && resource.Type == Type && resource.Id == Id;
  public override int GetHashCode() => HashCode.Combine(RealmId, Type, Id);
  public override string ToString()
  {
    string entity = string.Join(ResourceSeparator, Type, Convert.ToBase64String(Id.ToByteArray()).ToUriSafeBase64());
    Entity? realm = RealmId.HasValue ? new(Realm.EntityType, RealmId.Value) : null;
    return RealmId.HasValue ? string.Join(ScopeSeparator, realm, entity) : entity;
  }
}
