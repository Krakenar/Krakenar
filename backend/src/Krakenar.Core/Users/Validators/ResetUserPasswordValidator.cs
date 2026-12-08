using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Users.Validators;

public sealed class ResetUserPasswordValidator : AbstractValidator<ResetUserPasswordPayload>
{
  public ResetUserPasswordValidator(IPasswordSettings passwordSettings)
  {
    RuleFor(x => x.Password).Password(passwordSettings);
  }
}
