using Krakenar.Core.Fields;

namespace Krakenar.Core.Contents;

public sealed class FieldTypeCannotBeChangedException : ConflictException
{
  public FieldTypeCannotBeChangedException(ContentType contentType, FieldDefinition fieldDefinition, FieldTypeId expectedFieldTypeId)
    : base("The field type of an existing field definition cannot be changed.")
  {
    Data["RealmId"] = contentType.RealmId?.ToGuid();
    Data["ContentTypeId"] = contentType.EntityId;
    Data["FieldDefinitionId"] = fieldDefinition.Id;
    Data["ExpectedFieldTypeId"] = expectedFieldTypeId.EntityId;
    Data["AttemptedFieldTypeId"] = fieldDefinition.FieldTypeId.EntityId;
    Data["PropertyName"] = nameof(FieldDefinition.FieldTypeId);
  }
}
