using Krakenar.Core.Realms;

namespace Krakenar.Core.Messages;

public sealed class MessageId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public MessageId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, Message.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public MessageId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, Message.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public MessageId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(Message.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static MessageId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(Message.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is MessageId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
