using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields;

public sealed class FieldUniqueNameAlreadyUsedException : ConflictException
{
  public FieldUniqueNameAlreadyUsedException(ContentType contentType, FieldDefinition fieldDefinition, Guid conflictId)
    : base("The specified unique name is already used by another field definition in the content type.")
  {
    Data["RealmId"] = contentType.RealmId?.ToGuid();
    Data["ContentTypeId"] = contentType.EntityId;
    Data["FieldDefinitionId"] = fieldDefinition.Id;
    Data["ConflictId"] = conflictId;
    Data["AttemptedValue"] = fieldDefinition.UniqueName.Value;
    Data["PropertyName"] = nameof(FieldDefinition.UniqueName);
  }
}
