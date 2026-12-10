using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Passwords.Validators;

public sealed class CreateOneTimePasswordValidator : AbstractValidator<CreateOneTimePasswordPayload>
{
  public CreateOneTimePasswordValidator()
  {
    RuleFor(x => x.Length).GreaterThan(0);

    When(x => x.ExpiresOn.HasValue, () => RuleFor(x => x.ExpiresOn!.Value).Future());
    RuleFor(x => x.MaximumAttempts).GreaterThan(0);

    RuleFor(x => x.CustomAttributes).CustomAttributes();
    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
