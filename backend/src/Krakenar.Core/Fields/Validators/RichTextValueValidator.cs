using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class RichTextValueValidator : IFieldValueValidator
{
  private readonly IRichTextSettings _settings;

  public RichTextValueValidator(IRichTextSettings settings)
  {
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, string propertyName, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 2);

    string attemptedValue = fieldValue.Value;
    if (attemptedValue.Length < _settings.MinimumLength)
    {
      ValidationFailure failure = new(propertyName, $"The length of the value must be at least {_settings.MinimumLength} characters.", attemptedValue)
      {
        CustomState = new { _settings.MinimumLength }, // TODO(fpion): typed object
        ErrorCode = "MinimumLengthValidator"
      };
      failures.Add(failure);
    }
    if (attemptedValue.Length > _settings.MaximumLength)
    {
      ValidationFailure failure = new(propertyName, $"The length of the value may not exceed {_settings.MaximumLength} characters.", attemptedValue)
      {
        CustomState = new { _settings.MaximumLength }, // TODO(fpion): typed object
        ErrorCode = "MaximumLengthValidator"
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
