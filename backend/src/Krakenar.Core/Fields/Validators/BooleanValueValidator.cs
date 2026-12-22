using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class BooleanValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<IBooleanSettings> _customState;

  public BooleanValueValidator(FieldDefinition fieldDefinition, IBooleanSettings settings)
  {
    _customState = FieldSettingsState<IBooleanSettings>.Create(fieldDefinition, settings);
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 1);

    string attemptedValue = fieldValue.Value;
    if (!bool.TryParse(attemptedValue, out _))
    {
      ValidationFailure failure = new("FieldValues", "The value is not a valid boolean.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = nameof(BooleanValueValidator)
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
