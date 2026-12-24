using Krakenar.Core.Realms;

namespace Krakenar.Core.Fields;

public sealed class FieldTypeId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public FieldTypeId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, FieldType.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public FieldTypeId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, FieldType.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public FieldTypeId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(FieldType.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static FieldTypeId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(FieldType.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is FieldTypeId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
