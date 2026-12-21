using FluentValidation.Results;

namespace Krakenar.Core.Fields.Validators;

public sealed class IncompatibleFieldFailure : ValidationFailure
{
  public IncompatibleFieldFailure(FieldDefinition fieldDefinition, FieldValue fieldValue) : base()
  {
    AttemptedValue = fieldValue.Value;
    CustomState = FieldDefinitionState.Create(fieldDefinition);
    ErrorCode = "IncompatibleFieldValidator";
    ErrorMessage = fieldDefinition.IsInvariant
      ? "The field is defined as invariant, but was provided for localized content."
      : "The field is defined as localized, but was provided for invariant content.";
    PropertyName = "FieldValues";
  }
}
