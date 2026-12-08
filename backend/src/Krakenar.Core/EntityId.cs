using Krakenar.Core.Realms;
using Logitar;

namespace Krakenar.Core;

public interface IEntityProvider
{
  EntityId GetEntityId();
}

public sealed class EntityId
{
  public const char EntitySeparator = ':';
  public const char ScopeSeparator = '|';

  public Guid? RealmId { get; }
  public string Type { get; }
  public Guid Id { get; }

  public EntityId(string type, Guid id, Guid? realmId = null)
  {
    RealmId = realmId;
    Type = type;
    Id = id;
  }

  public static EntityId Parse(string value, string? expectedType = null)
  {
    string[] values = value.Split(ScopeSeparator);
    if (values.Length > 2)
    {
      throw new ArgumentException("The value is not a valid entity identifier.", nameof(value));
    }

    EntityId? realm = values.Length < 2 ? null : Parse(values.First(), Realm.EntityType);

    string[] entity = values.Last().Split(EntitySeparator);
    if (entity.Length != 2)
    {
      throw new ArgumentException("The value does not contain a valid entity.", nameof(value));
    }

    string type = entity[0];
    if (expectedType is not null && expectedType != type)
    {
      throw new ArgumentException($"The entity type '{type}' was not expected ({expectedType}).", nameof(value));
    }

    Guid id = new(Convert.FromBase64String(entity[1].FromUriSafeBase64()));

    return new EntityId(type, id, realm?.Id);
  }

  public override bool Equals(object? obj) => obj is EntityId entity && entity.RealmId == RealmId && entity.Type == Type && entity.Id == Id;
  public override int GetHashCode() => HashCode.Combine(RealmId, Type, Id);
  public override string ToString()
  {
    string entity = string.Join(EntitySeparator, Type, Convert.ToBase64String(Id.ToByteArray()).ToUriSafeBase64());
    EntityId? realm = RealmId.HasValue ? new(Realm.EntityType, RealmId.Value) : null;
    return RealmId.HasValue ? string.Join(ScopeSeparator, realm, entity) : entity;
  }
}
