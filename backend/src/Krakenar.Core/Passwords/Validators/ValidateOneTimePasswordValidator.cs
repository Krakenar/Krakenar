using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Passwords.Validators;

public sealed class ValidateOneTimePasswordValidator : AbstractValidator<ValidateOneTimePasswordPayload>
{
  public ValidateOneTimePasswordValidator()
  {
    RuleFor(x => x.Password).NotEmpty();

    RuleFor(x => x.CustomAttributes).CustomAttributes();
    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
