using Krakenar.Core.Realms;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Roles;

public sealed class RoleId : IEntityProvider2
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public RoleId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, Role.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public RoleId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, Role.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public RoleId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(Role.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static RoleId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(Role.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is RoleId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
