using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields;

public sealed class IncompatibleFieldDefinitionException : ConflictException
{
  public IncompatibleFieldDefinitionException(ContentType contentType, FieldDefinition fieldDefinition)
    : base("A variant field definition cannot be added to an invariant content type.")
  {
    Data["RealmId"] = contentType.RealmId?.ToGuid();
    Data["ContentTypeId"] = contentType.EntityId;
    Data["FieldId"] = fieldDefinition.Id;
    Data["PropertyName"] = nameof(FieldDefinition.IsInvariant);
  }
}
