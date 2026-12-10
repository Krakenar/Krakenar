using Krakenar.EventSourcing;

namespace Krakenar.Core.Realms;

public sealed class RealmId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId(StreamId streamId)
  {
    _ = EntityKey.Parse(streamId.Value, Realm.EntityType);
    StreamId = streamId;
  }

  public RealmId(string value)
  {
    _ = EntityKey.Parse(value, Realm.EntityType);
    StreamId = new StreamId(value);
  }

  public RealmId(Guid entityId)
  {
    EntityKey entity = new(Realm.EntityType, entityId);
    StreamId = new StreamId(entity.ToString());
  }

  public static RealmId NewId() => new(Guid.NewGuid());
  public Guid ToGuid() => EntityKey.Parse(Value).Id;

  public EntityKey GetEntityKey() => new(Realm.EntityType, ToGuid());

  public override bool Equals(object? obj) => obj is RealmId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
