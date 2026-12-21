using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class RichTextValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<IRichTextSettings> _customState;
  private readonly IRichTextSettings _settings;

  public RichTextValueValidator(FieldDefinition fieldDefinition, IRichTextSettings settings)
  {
    _customState = FieldSettingsState<IRichTextSettings>.Create(fieldDefinition, settings);
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 2);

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

    return Task.FromResult(new ValidationResult(failures));
  }
}
