using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Tokens.Validators;

public sealed class ValidateTokenValidator : AbstractValidator<ValidateTokenPayload>
{
  public ValidateTokenValidator()
  {
    RuleFor(x => x.Token).Token();

    When(x => !string.IsNullOrWhiteSpace(x.Secret), () => RuleFor(x => x.Secret!).SigningKey());
    When(x => !string.IsNullOrWhiteSpace(x.Audience), () => RuleFor(x => x.Audience!).TokenAudience());
    When(x => !string.IsNullOrWhiteSpace(x.Issuer), () => RuleFor(x => x.Issuer!).TokenIssuer());
    When(x => !string.IsNullOrWhiteSpace(x.Type), () => RuleFor(x => x.Type!).TokenType());
  }
}
