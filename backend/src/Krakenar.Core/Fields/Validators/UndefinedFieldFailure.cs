using FluentValidation.Results;
using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields.Validators;

public sealed class UndefinedFieldFailure : ValidationFailure
{
  public UndefinedFieldFailure(ContentType contentType, Guid fieldDefinitionId, FieldValue fieldValue) : this(contentType, fieldValue)
  {
    CustomState = FieldDefinitionState.Create(fieldDefinitionId);
  }

  public UndefinedFieldFailure(ContentType contentType, string fieldIdOrUniqueName, FieldValue fieldValue) : this(contentType, fieldValue)
  {
    CustomState = Guid.TryParse(fieldIdOrUniqueName, out Guid id)
      ? FieldDefinitionState.Create(id)
      : FieldDefinitionState.Create(fieldIdOrUniqueName);
  }

  private UndefinedFieldFailure(ContentType contentType, FieldValue fieldValue) : base()
  {
    AttemptedValue = fieldValue.Value;
    ErrorCode = "FieldDefinitionValidator";
    ErrorMessage = $"The field is not defined on content type '{contentType.DisplayName?.Value ?? contentType.UniqueName.Value}'.";
    PropertyName = "FieldValues";
  }
}
