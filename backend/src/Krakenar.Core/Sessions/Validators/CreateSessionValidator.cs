using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Sessions.Validators;

public sealed class CreateSessionValidator : AbstractValidator<CreateSessionPayload>
{
  private const int CustomIdentifierMaximumLength = Identifier.MaximumLength + 1 + CustomIdentifierValue.MaximumLength;

  public CreateSessionValidator()
  {
    RuleFor(x => x.User).NotEmpty().MaximumLength(CustomIdentifierMaximumLength);

    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
