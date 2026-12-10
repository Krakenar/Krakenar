using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Passwords.Validators;

internal sealed class ValidateOneTimePasswordValidator : AbstractValidator<ValidateOneTimePasswordPayload>
{
  public ValidateOneTimePasswordValidator()
  {
    RuleFor(x => x.Password).NotEmpty();

    RuleFor(x => x.CustomAttributes).CustomAttributes();
  }
}
