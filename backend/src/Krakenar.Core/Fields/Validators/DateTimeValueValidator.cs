using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;
using Logitar;

namespace Krakenar.Core.Fields.Validators;

public sealed class DateTimeValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<IDateTimeSettings> _customState;
  private readonly IDateTimeSettings _settings;

  public DateTimeValueValidator(FieldDefinition fieldDefinition, IDateTimeSettings settings)
  {
    _customState = FieldSettingsState.Create<IDateTimeSettings>(fieldDefinition, settings);
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 2);

    string attemptedValue = fieldValue.Value;
    if (DateTime.TryParse(attemptedValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
    {
      DateTime dateTime = parsed.AsUniversalTime();
      DateTime? minimumValue = _settings.MinimumValue?.AsUniversalTime();
      DateTime? maximumValue = _settings.MaximumValue?.AsUniversalTime();
      if (dateTime < minimumValue)
      {
        ValidationFailure failure = new("FieldValues", $"The value must be greater than or equal to {minimumValue}.", attemptedValue)
        {
          CustomState = _customState,
          ErrorCode = "GreaterThanOrEqualValidator"
        };
        failures.Add(failure);
      }
      if (dateTime > maximumValue)
      {
        ValidationFailure failure = new("FieldValues", $"The value must be less than or equal to {maximumValue}.", attemptedValue)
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
