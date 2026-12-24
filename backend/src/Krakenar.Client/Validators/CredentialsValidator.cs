using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Client.Validators;

internal sealed class CredentialsValidator : AbstractValidator<Credentials>
{
  public CredentialsValidator()
  {
    RuleFor(x => x.Username).NotEmpty();
    RuleFor(x => x.Password).NotEmpty();
  }
}
