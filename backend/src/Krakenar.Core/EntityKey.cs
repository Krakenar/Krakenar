using Krakenar.Core.Realms;
using Krakenar.EventSourcing;

namespace Krakenar.Core;

public interface IEntityProvider2
{
  EntityKey GetEntityKey();
}

public sealed class EntityKey
{
  public const char EntitySeparator = ':';
  public const char ScopeSeparator = '|';

  public RealmId? RealmId { get; }
  public string Type { get; }
  public Guid Id { get; }

  public EntityKey(string type, Guid id, RealmId? realmId = null)
  {
    RealmId = realmId;
    Type = type;
    Id = id;
  }

  public static EntityKey Parse(string value, string? expectedType = null)
  {
    string[] values = value.Split(ScopeSeparator);
    if (values.Length > 2)
    {
      throw new ArgumentException("The value is not a valid entity identifier.", nameof(value));
    }

    RealmId? realmId = values.Length == 2 ? new(values.First()) : null;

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

    Guid id = StringHelper.Base64UrlToGuid(entity[1]);

    return new EntityKey(type, id, realmId);
  }

  public override bool Equals(object? obj) => obj is EntityKey entity && Equals(entity.RealmId, RealmId) && entity.Type == Type && entity.Id == Id;
  public override int GetHashCode() => HashCode.Combine(RealmId, Type, Id);
  public override string ToString()
  {
    string entity = string.Join(EntitySeparator, Type, StringHelper.ToBase64Url(Id));
    return RealmId is null ? entity : string.Join(ScopeSeparator, RealmId, entity);
  }
}
