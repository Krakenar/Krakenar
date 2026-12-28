using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Contacts.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Tokens.Validators;

public sealed class CreateTokenValidator : AbstractValidator<CreateTokenPayload>
{
  public CreateTokenValidator()
  {
    When(x => !string.IsNullOrWhiteSpace(x.Algorithm), () => RuleFor(x => x.Algorithm!).TokenAlgorithm());
    When(x => !string.IsNullOrWhiteSpace(x.Audience), () => RuleFor(x => x.Audience!).TokenAudience());
    When(x => !string.IsNullOrWhiteSpace(x.Issuer), () => RuleFor(x => x.Issuer!).TokenIssuer());
    When(x => x.LifetimeSeconds.HasValue, () => RuleFor(x => x.LifetimeSeconds!.Value).TokenLifetime());
    When(x => !string.IsNullOrWhiteSpace(x.Secret), () => RuleFor(x => x.Secret!).SigningKey());
    When(x => !string.IsNullOrWhiteSpace(x.Type), () => RuleFor(x => x.Type!).TokenType());

    When(x => !string.IsNullOrWhiteSpace(x.Subject), () => RuleFor(x => x.Subject!).TokenSubject());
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
