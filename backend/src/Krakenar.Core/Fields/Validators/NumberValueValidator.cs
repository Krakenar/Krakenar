using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class NumberValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<INumberSettings> _customState;
  private readonly INumberSettings _settings;

  public NumberValueValidator(FieldDefinition fieldDefinition, INumberSettings settings)
  {
    _customState = FieldSettingsState<INumberSettings>.Create(fieldDefinition, settings);
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 2);

    string attemptedValue = fieldValue.Value;
    if (double.TryParse(attemptedValue, out double number))
    {
      if (number < _settings.MinimumValue)
      {
        ValidationFailure failure = new("FieldValues", $"The value must be greater than or equal to {_settings.MinimumValue}.", attemptedValue)
        {
          CustomState = _customState,
          ErrorCode = "GreaterThanOrEqualValidator"
        };
        failures.Add(failure);
      }
      if (number > _settings.MaximumValue)
      {
        ValidationFailure failure = new("FieldValues", $"The value must be less than or equal to {_settings.MaximumValue}.", attemptedValue)
        {
          CustomState = _customState,
          ErrorCode = "LessThanOrEqualValidator"
        };
        failures.Add(failure);
      }
    }
    else
    {
      ValidationFailure failure = new("FieldValues", "The value is not a valid number.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = nameof(NumberValueValidator)
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
