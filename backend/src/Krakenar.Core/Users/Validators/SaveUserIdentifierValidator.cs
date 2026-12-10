using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Users.Validators;

public sealed class SaveUserIdentifierValidator : AbstractValidator<SaveUserIdentifierPayload>
{
  public SaveUserIdentifierValidator()
  {
    RuleFor(x => x.Value).CustomIdentifierValue();
  }
}
