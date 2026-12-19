using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class FieldDefinitionEntity
{
  public int FieldDefinitionId { get; private set; }

  public ContentTypeEntity? ContentType { get; private set; }
  public int ContentTypeId { get; private set; }

  public Guid Id { get; private set; }
  public int Order { get; private set; }

  public FieldTypeEntity? FieldType { get; private set; }
  public int FieldTypeId { get; private set; }

  public bool IsInvariant { get; private set; }
  public bool IsRequired { get; private set; }
  public bool IsIndexed { get; private set; }
  public bool IsUnique { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }
  public string? Placeholder { get; private set; }

  public FieldDefinitionEntity(ContentTypeEntity contentType, FieldTypeEntity fieldType, int order, ContentTypeFieldChanged @event)
  {
    ContentType = contentType;
    ContentTypeId = contentType.ContentTypeId;

    Id = @event.Field.Id;
    Order = order;

    Apply(fieldType, @event);
  }

  private FieldDefinitionEntity()
  {
  }

  public void Apply(FieldTypeEntity fieldType, ContentTypeFieldChanged @event)
  {
    FieldDefinition field = @event.Field;

    FieldType = fieldType;
    FieldTypeId = fieldType.FieldTypeId;

    IsInvariant = field.IsInvariant;
    IsRequired = field.IsRequired;
    IsIndexed = field.IsIndexed;
    IsUnique = field.IsUnique;

    UniqueName = field.UniqueName.Value;
    DisplayName = field.DisplayName?.Value;
    Description = field.Description?.Value;
    Placeholder = field.Placeholder?.Value;
  }

  public void SetOrder(int order) => Order = order;

  public override bool Equals(object? obj) => obj is FieldDefinitionEntity field && field.FieldDefinitionId == FieldDefinitionId;
  public override int GetHashCode() => FieldDefinitionId.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (ContentTypeFieldId={FieldDefinitionId})";
}
