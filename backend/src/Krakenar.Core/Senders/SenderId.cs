using Krakenar.Core.Realms;

namespace Krakenar.Core.Senders;

public sealed class SenderId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public SenderId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, Sender.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public SenderId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, Sender.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public SenderId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(Sender.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static SenderId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(Sender.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is SenderId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
