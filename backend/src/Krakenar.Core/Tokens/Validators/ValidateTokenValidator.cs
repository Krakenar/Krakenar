using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Tokens.Validators;

public sealed class ValidateTokenValidator : AbstractValidator<ValidateTokenPayload>
{
  public const int MaximumTokenLength = 8192;

  public ValidateTokenValidator()
  {
    RuleFor(x => x.Token).NotEmpty().MaximumLength(MaximumTokenLength);

    When(x => !string.IsNullOrWhiteSpace(x.Secret), () => RuleFor(x => x.Secret!).SigningKey());
  }
}
