using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Contacts.Validators;

namespace Krakenar.Core.Tokens.Validators;

public sealed class CreateTokenValidator : AbstractValidator<CreateTokenPayload>
{
  public CreateTokenValidator()
  {
    RuleFor(x => x.LifetimeSeconds).GreaterThan(0);
    // TODO(fpion): Secret

    When(x => x.Email is not null, () => RuleFor(x => x.Email!).SetValidator(new EmailValidator()));
    RuleForEach(x => x.Claims).SetValidator(new ClaimValidator());
  }
}
