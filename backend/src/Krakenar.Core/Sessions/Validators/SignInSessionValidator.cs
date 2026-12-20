using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Sessions.Validators;

public sealed class SignInSessionValidator : AbstractValidator<SignInSessionPayload>
{
  public SignInSessionValidator()
  {
    RuleFor(x => x.Username).NotEmpty();
    RuleFor(x => x.Password).NotEmpty();

    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
