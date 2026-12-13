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
    RuleFor(x => x.Claims).Must(HaveUniqueNames)
      .WithErrorCode("ClaimsValidator")
      .WithMessage("'{PropertyName}' may only contain unique claim names.");
    RuleForEach(x => x.Claims).SetValidator(new ClaimValidator());
  }

  private static bool HaveUniqueNames(IEnumerable<ClaimDto> claims)
  {
    HashSet<string> names = new(capacity: claims.Count());
    foreach (ClaimDto claim in claims)
    {
      if (!names.Add(claim.Name))
      {
        return false;
      }
    }
    return true;
  }
}
