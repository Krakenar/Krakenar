using Krakenar.Core.Realms;

namespace Krakenar.Core.Templates;

public sealed class TemplateId : IEntityProvider
{
  public StreamId StreamId { get; }
  public string Value => StreamId.Value;

  public RealmId? RealmId { get; }
  public Guid EntityId { get; }

  public TemplateId(StreamId streamId)
  {
    EntityKey entity = EntityKey.Parse(streamId.Value, Template.EntityType);

    StreamId = streamId;

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public TemplateId(string value)
  {
    EntityKey entity = EntityKey.Parse(value, Template.EntityType);

    StreamId = new StreamId(value);

    RealmId = entity.RealmId;
    EntityId = entity.Id;
  }

  public TemplateId(RealmId? realmId, Guid entityId)
  {
    EntityKey entity = new(Template.EntityType, entityId, realmId);

    StreamId = new StreamId(entity.ToString());

    RealmId = realmId;
    EntityId = entityId;
  }

  public static TemplateId NewId(RealmId? realmId) => new(realmId, Guid.NewGuid());

  public EntityKey GetEntityKey() => new(Template.EntityType, EntityId, RealmId);

  public override bool Equals(object? obj) => obj is TemplateId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
