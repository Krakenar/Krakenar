using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields.Events;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Fields;

public sealed class FieldType : AggregateRoot, IEntityProvider
{
  public const string EntityType = "FieldType";

  public new FieldTypeId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The field type has not been initialized.");
  public DisplayName? DisplayName { get; private set; }
  public Description? Description { get; private set; }

  public DataType DataType { get; private set; }
  private FieldTypeSettings? _settings = null;
  public FieldTypeSettings Settings => _settings ?? throw new InvalidOperationException("The field type has not been initialized.");

  public FieldType() : base()
  {
  }

  public FieldType(FieldTypeId id, UniqueName uniqueName, FieldTypeSettings settings, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    Raise(new FieldTypeCreated(uniqueName, settings.DataType), createdOn, party);

    SetSettings(settings, createdOn, party);
  }
  private void Handle(FieldTypeCreated @event)
  {
    _uniqueName = @event.UniqueName;

    DataType = @event.DataType;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new FieldTypeDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void SetSettings(FieldTypeSettings settings, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (DataType != settings.DataType)
    {
      throw new FieldDataTypeMismatchException(this, settings.DataType, nameof(settings));
    }

    switch (settings)
    {
      case BooleanSettings boolean:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeBooleanSettingsChanged(boolean), changedOn, party);
        }
        break;
      case DateTimeSettings dateTime:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeDateTimeSettingsChanged(dateTime), changedOn, party);
        }
        break;
      case NumberSettings number:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeNumberSettingsChanged(number), changedOn, party);
        }
        break;
      case RelatedContentSettings relatedContent:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeRelatedContentSettingsChanged(relatedContent), changedOn, party);
        }
        break;
      case RichTextSettings richText:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeRichTextSettingsChanged(richText), changedOn, party);
        }
        break;
      case SelectSettings select:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeSelectSettingsChanged(select), changedOn, party);
        }
        break;
      case StringSettings @string:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeStringSettingsChanged(@string), changedOn, party);
        }
        break;
      case TagsSettings tags:
        if (!Equals(_settings, settings))
        {
          Raise(new FieldTypeTagsSettingsChanged(tags), changedOn, party);
        }
        break;
      default:
        throw new DataTypeNotSupportedException(settings.DataType);
    }
  }
  private void Handle(FieldTypeBooleanSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(FieldTypeDateTimeSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(FieldTypeNumberSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(FieldTypeRelatedContentSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(FieldTypeRichTextSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(FieldTypeSelectSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(FieldTypeStringSettingsChanged @event)
  {
    _settings = @event.Settings;
  }
  private void Handle(FieldTypeTagsSettingsChanged @event)
  {
    _settings = @event.Settings;
  }

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(UniqueName, uniqueName))
    {
      Raise(new FieldTypeUniqueNameChanged(uniqueName), changedOn, party);
    }
  }
  private void Handle(FieldTypeUniqueNameChanged @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public void Update(Optional<DisplayName>? displayName, Optional<Description>? description, DateTime? updatedOn = null, ActingParty? party = null)
  {
    FieldTypeUpdated @event = new(
      displayName is null || Equals(DisplayName, displayName.Value) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(FieldTypeUpdated @event)
  {
    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value;
    }
  }

  public override string ToString() => $"{DisplayName?.Value ?? UniqueName.Value} | {base.ToString()}";
}
