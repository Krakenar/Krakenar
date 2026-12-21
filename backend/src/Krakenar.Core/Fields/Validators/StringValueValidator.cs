using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;
using System.Text.RegularExpressions;

namespace Krakenar.Core.Fields.Validators;

public sealed class StringValueValidator : IFieldValueValidator
{
  private readonly IStringSettings _settings;

  public StringValueValidator(IStringSettings settings)
  {
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, string propertyName, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 3);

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
    if (_settings.Pattern is not null && !Regex.IsMatch(attemptedValue, _settings.Pattern))
    {
      ValidationFailure failure = new(propertyName, $"The value must match the pattern '{_settings.Pattern}'.", attemptedValue)
      {
        CustomState = new { _settings.Pattern }, // TODO(fpion): typed object
        ErrorCode = "RegularExpressionValidator"
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
