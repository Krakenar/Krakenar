using Krakenar.Core.Realms;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Localization;

public sealed class LanguageId : IEntityProvider2
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public LanguageId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, Language.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public LanguageId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, Language.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public LanguageId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(Language.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static LanguageId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(Language.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is LanguageId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
