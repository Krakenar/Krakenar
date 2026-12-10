using Krakenar.Core.Realms;

namespace Krakenar.Core.Passwords;

public sealed class OneTimePasswordId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public OneTimePasswordId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, OneTimePassword.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public OneTimePasswordId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, OneTimePassword.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public OneTimePasswordId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(OneTimePassword.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static OneTimePasswordId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(OneTimePassword.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is OneTimePasswordId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
