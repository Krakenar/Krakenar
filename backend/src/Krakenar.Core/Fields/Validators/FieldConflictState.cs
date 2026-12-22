using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields.Validators;

public sealed record FieldConflictState(Guid? Id, string? Name, Guid ContentId) : FieldDefinitionState(Id, Name)
{
  public static FieldConflictState Create(FieldDefinition fieldDefinition, ContentId contentId)
    => new(fieldDefinition.Id, fieldDefinition.UniqueName.Value, contentId.EntityId);
}
