using FluentValidation;
using Krakenar.Contracts.Tokens;

namespace Krakenar.Core.Tokens.Validators;

public sealed class ValidateTokenValidator : AbstractValidator<ValidateTokenPayload>
{
  public ValidateTokenValidator()
  {
    RuleFor(x => x.Token).NotEmpty();

    // TODO(fpion): Secret
  }
}
