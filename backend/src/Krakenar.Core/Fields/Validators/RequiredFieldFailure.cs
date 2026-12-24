using FluentValidation.Results;

namespace Krakenar.Core.Fields.Validators;

public sealed class RequiredFieldFailure : ValidationFailure
{
  public RequiredFieldFailure(FieldDefinition fieldDefinition) : base()
  {
    CustomState = FieldDefinitionState.Create(fieldDefinition);
    ErrorCode = "RequiredFieldValidator";
    ErrorMessage = "The specified field is missing.";
    PropertyName = "FieldValues";
  }
}
