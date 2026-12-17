using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

public sealed class ContentTypeId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public ContentTypeId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, ContentType.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public ContentTypeId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, ContentType.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public ContentTypeId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(ContentType.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static ContentTypeId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(ContentType.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is ContentTypeId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
