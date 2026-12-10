using Krakenar.Core.Realms;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Sessions;

public sealed class SessionId : IEntityProvider2
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public SessionId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, Session.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public SessionId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, Session.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public SessionId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(Session.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static SessionId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(Session.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is SessionId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
