using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class StringValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<IStringSettings> _customState;
  private readonly IStringSettings _settings;

  public StringValueValidator(FieldDefinition fieldDefinition, IStringSettings settings)
  {
    _customState = FieldSettingsState<IStringSettings>.Create(fieldDefinition, settings);
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 3);

    string attemptedValue = fieldValue.Value;
    if (attemptedValue.Length < _settings.MinimumLength)
    {
      ValidationFailure failure = new("FieldValues", $"The length of the value must be at least {_settings.MinimumLength} characters.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = "MinimumLengthValidator"
      };
      failures.Add(failure);
    }
    if (attemptedValue.Length > _settings.MaximumLength)
    {
      ValidationFailure failure = new("FieldValues", $"The length of the value may not exceed {_settings.MaximumLength} characters.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = "MaximumLengthValidator"
      };
      failures.Add(failure);
    }
    if (_settings.Pattern is not null && !Regex.IsMatch(attemptedValue, _settings.Pattern))
    {
      ValidationFailure failure = new("FieldValues", $"The value must match the pattern '{_settings.Pattern}'.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = "RegularExpressionValidator"
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
