using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Sessions.Validators;

public sealed class CreateSessionValidator : AbstractValidator<CreateSessionPayload>
{
  public CreateSessionValidator()
  {
    RuleFor(x => x.User).NotEmpty();

    RuleFor(x => x.CustomAttributes).CustomAttributes();
    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
