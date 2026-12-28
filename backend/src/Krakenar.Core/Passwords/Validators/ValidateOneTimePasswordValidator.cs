using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Passwords.Validators;

public sealed class ValidateOneTimePasswordValidator : AbstractValidator<ValidateOneTimePasswordPayload>
{
  public ValidateOneTimePasswordValidator()
  {
    RuleFor(x => x.Password).NotEmpty().MaximumLength(Password.MaximumLength);

    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
