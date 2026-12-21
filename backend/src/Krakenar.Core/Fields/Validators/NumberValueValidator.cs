using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class NumberValueValidator : IFieldValueValidator
{
  private readonly INumberSettings _settings;

  public NumberValueValidator(INumberSettings settings)
  {
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, string propertyName, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 2);

    string attemptedValue = fieldValue.Value;
    if (double.TryParse(attemptedValue, out double number))
    {
      if (number < _settings.MinimumValue)
      {
        ValidationFailure failure = new(propertyName, $"The value must be greater than or equal to {_settings.MinimumValue}.", attemptedValue)
        {
          CustomState = new { _settings.MinimumValue }, // TODO(fpion): typed object
          ErrorCode = "GreaterThanOrEqualValidator"
        };
        failures.Add(failure);
      }
      if (number > _settings.MaximumValue)
      {
        ValidationFailure failure = new(propertyName, $"The value must be less than or equal to {_settings.MaximumValue}.", attemptedValue)
        {
          CustomState = new { _settings.MaximumValue }, // TODO(fpion): typed object
          ErrorCode = "LessThanOrEqualValidator"
        };
        failures.Add(failure);
      }
    }
    else
    {
      ValidationFailure failure = new(propertyName, "The value is not a valid number.", attemptedValue)
      {
        ErrorCode = nameof(NumberValueValidator)
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
