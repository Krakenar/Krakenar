using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class FieldTypeEntity : AggregateEntity, IRealmScopedEntity
{
  public int FieldTypeId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public DataType DataType { get; private set; }
  public string? Settings { get; private set; }

  public FieldTypeEntity(FieldTypeId fieldTypeId, int? realmId, FieldTypeCreated @event) : base(fieldTypeId.StreamId, @event)
  {
    RealmId = realmId;
    Id = fieldTypeId.EntityId;

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
    DataType = @event.DataType;
  }

  private FieldTypeEntity() : base()
  {
  }

  public void Apply(FieldTypeBooleanSettingsChanged @event)
  {
    base.Apply(@event);

    Settings = JsonSerializer.Serialize(new BooleanSettingsDto(@event.Settings));
  }

  public void Apply(FieldTypeDateTimeSettingsChanged @event)
  {
    base.Apply(@event);

    Settings = JsonSerializer.Serialize(new DateTimeSettingsDto(@event.Settings));
  }

  public void Apply(FieldTypeNumberSettingsChanged @event)
  {
    base.Apply(@event);

    Settings = JsonSerializer.Serialize(new NumberSettingsDto(@event.Settings));
  }

  public void Apply(FieldTypeRelatedContentSettingsChanged @event)
  {
    base.Apply(@event);

    Settings = JsonSerializer.Serialize(new RelatedContentSettingsDto(@event.Settings));
  }

  public void Apply(FieldTypeRichTextSettingsChanged @event)
  {
    base.Apply(@event);

    Settings = JsonSerializer.Serialize(new RichTextSettingsDto(@event.Settings));
  }

  public void Apply(FieldTypeSelectSettingsChanged @event)
  {
    base.Apply(@event);

    SelectSettingsDto settings = new(
      @event.Settings.Options.Select(option => new SelectOptionDto(option)),
      @event.Settings.IsMultiple);
    Settings = JsonSerializer.Serialize(settings);
  }

  public void Apply(FieldTypeStringSettingsChanged @event)
  {
    base.Apply(@event);

    Settings = JsonSerializer.Serialize(new StringSettingsDto(@event.Settings));
  }

  public void Apply(FieldTypeTagsSettingsChanged @event)
  {
    base.Apply(@event);

    Settings = JsonSerializer.Serialize(new TagsSettingsDto(@event.Settings));
  }

  public void Apply(FieldTypeUniqueNameChanged @event)
  {
    base.Apply(@event);

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  public void Apply(FieldTypeUpdated @event)
  {
    base.Apply(@event);

    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value?.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value?.Value;
    }
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    return actorIds;
  }

  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()}";
}
