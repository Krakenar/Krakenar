using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class DateTimeValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<IDateTimeSettings> _customState;
  private readonly IDateTimeSettings _settings;

  public DateTimeValueValidator(FieldDefinition fieldDefinition, IDateTimeSettings settings)
  {
    _customState = FieldSettingsState<IDateTimeSettings>.Create(fieldDefinition, settings);
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 2);

    string attemptedValue = fieldValue.Value;
    if (DateTime.TryParse(attemptedValue, out DateTime dateTime))
    {
      if (dateTime < _settings.MinimumValue)
      {
        ValidationFailure failure = new("FieldValues", $"The value must be greater than or equal to {_settings.MinimumValue}.", attemptedValue)
        {
          CustomState = _customState,
          ErrorCode = "GreaterThanOrEqualValidator"
        };
        failures.Add(failure);
      }
      if (dateTime > _settings.MaximumValue)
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
      ValidationFailure failure = new("FieldValues", "The value is not a valid DateTime.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = nameof(DateTimeValueValidator)
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
