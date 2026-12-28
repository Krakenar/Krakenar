using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Client.Validators;

internal sealed class CredentialsValidator : AbstractValidator<Credentials>
{
  internal const int UsernameMaximumLength = byte.MaxValue;
  internal const int PasswordMaximumLength = 128;

  public CredentialsValidator()
  {
    RuleFor(x => x.Username).NotEmpty().MaximumLength(UsernameMaximumLength);
    RuleFor(x => x.Password).NotEmpty().MaximumLength(PasswordMaximumLength);
  }
}
