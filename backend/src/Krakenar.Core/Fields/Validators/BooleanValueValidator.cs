using FluentValidation.Results;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class BooleanValueValidator : IFieldValueValidator
{
  private readonly IBooleanSettings _settings;

  public BooleanValueValidator(IBooleanSettings settings)
  {
    _settings = settings;
  }

  public Task<ValidationResult> ValidateAsync(FieldValue fieldValue, CancellationToken cancellationToken)
  {
    List<ValidationFailure> failures = new(capacity: 1);

    string attemptedValue = fieldValue.Value;
    if (!bool.TryParse(attemptedValue, out _))
    {
      ValidationFailure failure = new("FieldValues", "The value is not a valid boolean.", attemptedValue)
      {
        ErrorCode = nameof(BooleanValueValidator)
      };
      failures.Add(failure);
    }

    return Task.FromResult(new ValidationResult(failures));
  }
}
