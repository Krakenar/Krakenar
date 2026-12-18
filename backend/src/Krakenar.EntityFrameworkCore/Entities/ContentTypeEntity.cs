using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class ContentTypeEntity : AggregateEntity, IRealmScopedEntity
{
  public int ContentTypeId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public bool IsInvariant { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public int FieldCount { get; private set; }
  public List<FieldDefinitionEntity> Fields { get; private set; } = [];

  public ContentTypeEntity(ContentTypeId contentTypeId, int? realmId, ContentTypeCreated @event) : base(contentTypeId.StreamId, @event)
  {
    RealmId = realmId;
    Id = contentTypeId.EntityId;

    IsInvariant = @event.IsInvariant;

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  private ContentTypeEntity() : base()
  {
  }

  public void Apply(FieldTypeEntity fieldType, ContentTypeFieldChanged @event)
  {
    base.Apply(@event);

    FieldDefinitionEntity? field = Fields.SingleOrDefault(x => x.Id == @event.Field.Id);
    if (field is null)
    {
      Fields.Add(new FieldDefinitionEntity(this, fieldType, Fields.Count, @event));
      FieldCount = Fields.Count;
    }
    else
    {
      field.Apply(fieldType, @event);
    }
  }

  public void Apply(ContentTypeFieldRemoved @event)
  {
    base.Apply(@event);

    FieldDefinitionEntity? field = Fields.SingleOrDefault(x => x.Id == @event.FieldId);
    if (field is not null)
    {
      int order = field.Order;
      Fields.Remove(field);
      FieldCount = Fields.Count;

      foreach (FieldDefinitionEntity other in Fields.Where(x => x.Order > order))
      {
        other.SetOrder(other.Order - 1);
      }
    }
  }

  public void Apply(ContentTypeFieldsSwapped @event)
  {
    base.Apply(@event);

    FieldDefinitionEntity first = Fields.Single(x => x.Id == @event.FirstId);
    FieldDefinitionEntity second = Fields.Single(x => x.Id == @event.SecondId);

    int firstOrder = first.Order;
    first.SetOrder(second.Order);
    second.SetOrder(firstOrder);
  }

  public void Apply(ContentTypeUniqueNameChanged @event)
  {
    base.Apply(@event);

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  public void Apply(ContentTypeUpdated @event)
  {
    base.Apply(@event);

    if (@event.IsInvariant.HasValue)
    {
      IsInvariant = @event.IsInvariant.Value;
    }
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
    foreach (FieldDefinitionEntity field in Fields)
    {
      if (field.FieldType is not null)
      {
        actorIds.AddRange(field.FieldType.GetActorIds());
      }
    }
    return actorIds;
  }

  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()}";
}
