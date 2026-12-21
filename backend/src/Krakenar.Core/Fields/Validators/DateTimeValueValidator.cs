using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class DateTimeValueValidator : IFieldValueValidator
{
  private readonly IDateTimeSettings _settings;

  public DateTimeValueValidator(IDateTimeSettings settings)
  {
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, string propertyName, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 2);

    string attemptedValue = fieldValue.Value;
    if (DateTime.TryParse(attemptedValue, out DateTime dateTime))
    {
      if (dateTime < _settings.MinimumValue)
      {
        ValidationFailure failure = new(propertyName, $"The value must be greater than or equal to {_settings.MinimumValue}.", attemptedValue)
        {
          CustomState = new { _settings.MinimumValue }, // TODO(fpion): typed object
          ErrorCode = "GreaterThanOrEqualValidator"
        };
        failures.Add(failure);
      }
      if (dateTime > _settings.MaximumValue)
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
      ValidationFailure failure = new(propertyName, "The value is not a valid DateTime.", attemptedValue)
      {
        ErrorCode = nameof(DateTimeValueValidator)
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
