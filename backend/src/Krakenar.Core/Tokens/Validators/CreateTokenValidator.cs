using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Contacts.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Tokens.Validators;

public sealed class CreateTokenValidator : AbstractValidator<CreateTokenPayload>
{
  public CreateTokenValidator()
  {
    RuleFor(x => x.LifetimeSeconds).GreaterThan(0);
    When(x => !string.IsNullOrWhiteSpace(x.Secret), () => RuleFor(x => x.Secret!).SigningKey());

    When(x => x.Email is not null, () => RuleFor(x => x.Email!).SetValidator(new EmailValidator()));
    RuleForEach(x => x.Claims).SetValidator(new ClaimValidator()); // TODO(fpion): unique names?
  }
}
