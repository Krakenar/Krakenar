using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields;

public sealed class FieldDefinitionNotFoundException : NotFoundException
{
  public FieldDefinitionNotFoundException(ContentType contentType, string attemptedValue, string propertyName)
    : base("The specified field definition was not found in the content type.")
  {
    Data["RealmId"] = contentType.RealmId?.ToGuid();
    Data["ContentTypeId"] = contentType.EntityId;
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
