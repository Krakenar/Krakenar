using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

public sealed class ContentType : AggregateRoot, IEntityProvider
{
  public const string EntityType = "ContentType";

  public new ContentTypeId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  public bool IsInvariant { get; private set; }

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The content type has not been initialized.");
  public DisplayName? DisplayName { get; private set; }
  public Description? Description { get; private set; }

  private readonly Dictionary<Guid, int> _fieldIdIndex = [];
  private readonly Dictionary<Identifier, int> _fieldNameIndex = [];
  private readonly List<FieldDefinition> _fields = [];
  public IReadOnlyCollection<FieldDefinition> Fields => _fields.AsReadOnly();

  public ContentType() : base()
  {
  }

  public ContentType(ContentTypeId id, UniqueName uniqueName, bool isInvariant = false, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    Raise(new ContentTypeCreated(isInvariant, uniqueName), createdOn, party);
  }
  private void Handle(ContentTypeCreated @event)
  {
    IsInvariant = @event.IsInvariant;

    _uniqueName = @event.UniqueName;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new ContentTypeDeleted(), deletedOn, party);
    }
  }

  public FieldDefinition FindField(Guid id) => TryGetField(id) ?? throw new InvalidOperationException($"The field 'Id={id}' could not be found.");
  public FieldDefinition FindField(Identifier uniqueName) => TryGetField(uniqueName) ?? throw new InvalidOperationException($"The field 'UniqueName={uniqueName}' could not be found.");

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public bool HasField(Guid id) => TryGetField(id) is not null;
  public bool HasField(Identifier uniqueName) => TryGetField(uniqueName) is not null;

  public void RemoveField(Guid id, DateTime? removedOn = null, ActingParty? party = null)
  {
    if (!HasField(id))
    {
      throw new FieldDefinitionNotFoundException(this, id.ToString(), "FieldId");
    }

    Raise(new ContentTypeFieldRemoved(id), removedOn, party);
  }
  private void Handle(ContentTypeFieldRemoved @event)
  {
    int index = _fieldIdIndex[@event.FieldId];
    FieldDefinition field = _fields[index];
    _fields.RemoveAt(index);

    _fieldIdIndex.Remove(@event.FieldId);
    _fieldNameIndex.Remove(field.UniqueName);

    foreach (Guid fieldId in _fieldIdIndex.Keys.ToList())
    {
      if (_fieldIdIndex[fieldId] > index)
      {
        _fieldIdIndex[fieldId]--;
      }
    }
    foreach (Identifier uniqueName in _fieldNameIndex.Keys.ToList())
    {
      if (_fieldNameIndex[uniqueName] > index)
      {
        _fieldNameIndex[uniqueName]--;
      }
    }
  }

  public FieldDefinition? ResolveField(string idOrUniqueName)
  {
    if (Guid.TryParse(idOrUniqueName, out Guid id))
    {
      FieldDefinition? field = TryGetField(id);
      if (field is not null)
      {
        return field;
      }
    }

    try
    {
      return TryGetField(new Identifier(idOrUniqueName));
    }
    catch (ValidationException)
    {
      return null;
    }
  }

  public void SetField(FieldDefinition field, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (IsInvariant && !field.IsInvariant)
    {
      throw new IncompatibleFieldDefinitionException(this, field);
    }

    FieldDefinition? existingField = TryGetField(field.UniqueName);
    if (existingField is not null && existingField.Id != field.Id)
    {
      throw new FieldUniqueNameAlreadyUsedException(this, field, existingField.Id);
    }

    existingField = TryGetField(field.Id);
    if (existingField is null || existingField != field)
    {
      if (existingField is not null && !existingField.FieldTypeId.Equals(field.FieldTypeId))
      {
        throw new FieldTypeCannotBeChangedException(this, field, existingField.FieldTypeId);
      }

      Raise(new ContentTypeFieldChanged(field), changedOn, party);
    }
  }
  private void Handle(ContentTypeFieldChanged @event)
  {
    FieldDefinition field = @event.Field;
    bool found = _fieldIdIndex.TryGetValue(field.Id, out int index);
    if (found)
    {
      _fields[index] = field;

      Identifier uniqueName = _fieldNameIndex.Single(x => x.Value == index).Key;
      if (!Equals(uniqueName, field.UniqueName))
      {
        _fieldNameIndex.Remove(uniqueName);
        _fieldNameIndex[field.UniqueName] = index;
      }
    }
    else
    {
      index = _fields.Count;
      _fields.Add(field);
      _fieldIdIndex[field.Id] = index;
      _fieldNameIndex[field.UniqueName] = index;
    }
  }

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(UniqueName, uniqueName))
    {
      Raise(new ContentTypeUniqueNameChanged(uniqueName), changedOn, party);
    }
  }
  private void Handle(ContentTypeUniqueNameChanged @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public void SwapFields(string first, string second, DateTime? swappedOn = null, ActingParty? party = null)
  {
    FieldDefinition firstField = ResolveField(first) ?? throw new FieldDefinitionNotFoundException(this, first, "First");
    FieldDefinition secondField = ResolveField(second) ?? throw new FieldDefinitionNotFoundException(this, second, "Second");
    if (firstField.Id != secondField.Id)
    {
      Raise(new ContentTypeFieldsSwapped(firstField.Id, secondField.Id), swappedOn, party);
    }
  }
  private void Handle(ContentTypeFieldsSwapped @event)
  {
    int firstIndex = _fieldIdIndex[@event.FirstId];
    FieldDefinition source = _fields[firstIndex];

    int secondIndex = _fieldIdIndex[@event.SecondId];
    FieldDefinition destination = _fields[secondIndex];

    _fields[firstIndex] = destination;
    _fields[secondIndex] = source;

    _fieldIdIndex[source.Id] = secondIndex;
    _fieldIdIndex[destination.Id] = firstIndex;

    _fieldNameIndex[source.UniqueName] = secondIndex;
    _fieldNameIndex[destination.UniqueName] = firstIndex;
  }

  public FieldDefinition? TryGetField(Guid id) => _fieldIdIndex.TryGetValue(id, out int index) ? _fields[index] : null;
  public FieldDefinition? TryGetField(Identifier uniqueName) => _fieldNameIndex.TryGetValue(uniqueName, out int index) ? _fields[index] : null;

  public void Update(
    bool? isInvariant,
    Optional<DisplayName>? displayName,
    Optional<Description>? description,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    ContentTypeUpdated @event = new(
      isInvariant is null || IsInvariant == isInvariant.Value ? null : isInvariant,
      displayName is null || Equals(DisplayName, displayName.Value) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(ContentTypeUpdated @event)
  {
    if (@event.IsInvariant.HasValue)
    {
      IsInvariant = @event.IsInvariant.Value;
    }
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
