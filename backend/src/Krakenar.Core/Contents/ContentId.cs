using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

public sealed class ContentId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public ContentId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, Content.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public ContentId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, Content.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public ContentId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(Content.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static ContentId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(Content.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is ContentId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
