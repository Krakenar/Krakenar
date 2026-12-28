using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Passwords.Validators;

public sealed class CreateOneTimePasswordValidator : AbstractValidator<CreateOneTimePasswordPayload>
{
  public CreateOneTimePasswordValidator()
  {
    RuleFor(x => x.Length).InclusiveBetween(0, Password.MaximumLength);
    When(x => !string.IsNullOrWhiteSpace(x.Characters), () => RuleFor(x => x.Characters!).MaximumLength(Password.MaximumLength));
    When(x => !string.IsNullOrWhiteSpace(x.User), () => RuleFor(x => x.User!).MaximumLength(UniqueName.MaximumLength));

    When(x => x.ExpiresOn.HasValue, () => RuleFor(x => x.ExpiresOn!.Value).Future());
    RuleFor(x => x.MaximumAttempts).GreaterThan(0);

    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
