using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure;

public sealed class FluentValidationOptionsValidator<T> : IValidateOptions<T> where T : class
{
  private readonly IValidator<T> _validator;

  public FluentValidationOptionsValidator(IValidator<T> validator)
  {
    _validator = validator;
  }

  public ValidateOptionsResult Validate(string? name, T options)
  {
    ValidationResult result = _validator.Validate(options);
    return result.IsValid ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(result.Errors.Select(error => error.ErrorMessage));
  }
}
