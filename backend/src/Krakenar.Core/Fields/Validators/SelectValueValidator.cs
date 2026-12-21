using FluentValidation.Results;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class SelectValueValidator : IFieldValueValidator
{
  private readonly SelectSettings _settings;

  public SelectValueValidator(SelectSettings settings)
  {
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue field, string propertyName, CancellationToken cancellationToken)
  {
    string attemptedValue = field.Value;
    IReadOnlyCollection<string>? values = null;
    try
    {
      values = JsonSerializer.Deserialize<IReadOnlyCollection<string>>(attemptedValue);
    }
    catch (Exception)
    {
    }
    if (values is null || values.Count < 1)
    {
      ValidationFailure failure = new(propertyName, "The value must be a JSON-serialized non-empty string array.", attemptedValue)
      {
        ErrorCode = nameof(SelectValueValidator)
      };
      return Task.FromResult(new ValidationResult([failure]));
    }
    else if (values.Count > 1 && !_settings.IsMultiple)
    {
      ValidationFailure failure = new(propertyName, "Only one option may be selected.", attemptedValue)
      {
        ErrorCode = "MultipleValidator"
      };
      return Task.FromResult(new ValidationResult([failure]));
    }

    List<ValidationFailure> failures = new(capacity: values.Count);

    HashSet<string> allowedValues = [.. _settings.Options.Select(option => option.Value ?? option.Text)];
    foreach (string value in values)
    {
      if (!allowedValues.Contains(value))
      {
        ValidationFailure failure = new(propertyName, $"The value should be one of the following: {string.Join(", ", allowedValues)}.", value)
        {
          CustomState = new
          {
            AttemptedValue = value,
            AllowedValues = allowedValues
          }, // TODO(fpion): typed object
          ErrorCode = "OptionValidator"
        };
        failures.Add(failure);
      }
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
