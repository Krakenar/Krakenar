using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Users.Validators;

public sealed class ChangeUserPasswordValidator : AbstractValidator<ChangeUserPasswordPayload>
{
  public ChangeUserPasswordValidator(IPasswordSettings passwordSettings)
  {
    RuleFor(x => x.Current).NotEmpty().MaximumLength(Password.MaximumLength);
    RuleFor(x => x.Password).Password(passwordSettings);
  }
}
