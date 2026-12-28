using FluentValidation;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Tokens.Validators;

public sealed class ClaimValidator : AbstractValidator<ClaimDto>
{
  public ClaimValidator()
  {
    RuleFor(x => x.Name).Identifier();
    RuleFor(x => x.Value).NotEmpty().MaximumLength(1024);
    RuleFor(x => x.Type).MaximumLength(Url.MaximumLength);
  }
}
