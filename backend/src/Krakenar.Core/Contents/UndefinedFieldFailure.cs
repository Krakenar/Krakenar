using FluentValidation.Results;

namespace Krakenar.Core.Contents;

public sealed class UndefinedFieldFailure : ValidationFailure
{
  public UndefinedFieldFailure(ContentType contentType, string attemptedField, string propertyName) : base()
  {
    AttemptedValue = attemptedField;
    ErrorCode = "FieldDefinitionValidator";
    ErrorMessage = $"The field is not defined on content type '{contentType.DisplayName?.Value ?? contentType.UniqueName.Value}'.";
    PropertyName = propertyName;
  }
}
