using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Sessions.Validators;

public sealed class SignInSessionValidator : AbstractValidator<SignInSessionPayload>
{
  public SignInSessionValidator()
  {
    RuleFor(x => x.Username).NotEmpty().MaximumLength(UniqueName.MaximumLength);
    RuleFor(x => x.Password).NotEmpty().MaximumLength(Password.MaximumLength);

    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
