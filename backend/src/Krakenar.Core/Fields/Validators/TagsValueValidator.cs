using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class TagsValueValidator : IFieldValueValidator
{
  private readonly FieldSettingsState<ITagsSettings> _customState;

  public TagsValueValidator(FieldDefinition fieldDefinition, ITagsSettings settings)
  {
    _customState = FieldSettingsState<ITagsSettings>.Create(fieldDefinition, settings);
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 1);

    string attemptedValue = fieldValue.Value;
    IReadOnlyCollection<string>? tags = null;
    try
    {
      tags = JsonSerializer.Deserialize<IReadOnlyCollection<string>>(attemptedValue);
    }
    catch (Exception)
    {
    }
    if (tags is null || tags.Count < 1)
    {
      ValidationFailure failure = new("FieldValues", "The value must be a JSON-serialized non-empty string array.", attemptedValue)
      {
        CustomState = _customState,
        ErrorCode = nameof(TagsValueValidator)
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
