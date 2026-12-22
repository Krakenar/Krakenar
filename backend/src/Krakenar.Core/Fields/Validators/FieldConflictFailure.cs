using FluentValidation.Results;
using Krakenar.Core.Contents;

namespace Krakenar.Core.Fields.Validators;

public sealed class FieldConflictFailure : ValidationFailure
{
  public FieldConflictFailure(FieldDefinition fieldDefinition, FieldValue fieldValue, ContentId contentId) : base()
  {
    AttemptedValue = fieldValue.Value;
    CustomState = FieldConflictState.Create(fieldDefinition, contentId);
    ErrorCode = "UniqueFieldValidator";
    ErrorMessage = "The specified field value is already used.";
    PropertyName = "FieldValues";
  }
}
