using Krakenar.Core.Realms;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Users;

public sealed class UserId : IEntityProvider2
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public UserId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, User.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public UserId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, User.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public UserId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(User.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static UserId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(User.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is UserId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
