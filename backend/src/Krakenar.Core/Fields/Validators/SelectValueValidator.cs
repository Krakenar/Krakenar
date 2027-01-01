using FluentValidation.Results;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class SelectValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<SelectSettings> _customState;
  private readonly SelectSettings _settings;

  public SelectValueValidator(FieldDefinition fieldDefinition, SelectSettings settings)
  {
    _customState = FieldSettingsState.Create<SelectSettings>(fieldDefinition, settings);
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    string attemptedValue = fieldValue.Value;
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
      ValidationFailure failure = new("FieldValues", "The value must be a JSON-serialized non-empty string array.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = nameof(SelectValueValidator)
      };
      return Task.FromResult(new ValidationResult([failure]));
    }
    else if (values.Count > 1 && !_settings.IsMultiple)
    {
      ValidationFailure failure = new("FieldValues", "Only one option may be selected.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = "MultipleValidator"
      };
      return Task.FromResult(new ValidationResult([failure]));
    }

    List<ValidationFailure> failures = new(capacity: values.Count);

    HashSet<string> allowedValues = _settings.Options.Select(option => option.Value ?? option.Text).ToHashSet();
    foreach (string value in values)
    {
      if (!allowedValues.Contains(value))
      {
        ValidationFailure failure = new("FieldValues", $"The value should be one of the following: {string.Join(", ", allowedValues)}.", attemptedValue)
        {
          CustomState = SelectOptionState.Create(_customState, value),
          ErrorCode = "OptionValidator"
        };
        failures.Add(failure);
      }
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
