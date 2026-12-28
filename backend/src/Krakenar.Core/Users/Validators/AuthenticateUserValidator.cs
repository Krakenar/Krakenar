using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;

namespace Krakenar.Core.Users.Validators;

public sealed class AuthenticateUserValidator : AbstractValidator<AuthenticateUserPayload>
{
  public AuthenticateUserValidator()
  {
    RuleFor(x => x.Username).NotEmpty().MaximumLength(UniqueName.MaximumLength);
    RuleFor(x => x.Password).NotEmpty().MaximumLength(Password.MaximumLength);
  }
}
