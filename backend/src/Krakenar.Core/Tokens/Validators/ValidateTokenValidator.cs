using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Tokens.Validators;

public sealed class ValidateTokenValidator : AbstractValidator<ValidateTokenPayload>
{
  public ValidateTokenValidator()
  {
    RuleFor(x => x.Token).NotEmpty();

    When(x => !string.IsNullOrWhiteSpace(x.Secret), () => RuleFor(x => x.Secret!).SigningKey());
  }
}
