using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Validation;
using Logitar;

namespace Krakenar.Core.Passwords.Validators;

internal sealed class CreateOneTimePasswordValidator : AbstractValidator<CreateOneTimePasswordPayload>
{
  public CreateOneTimePasswordValidator()
  {
    RuleFor(x => x.Characters).NotEmpty();
    RuleFor(x => x.Length).GreaterThan(0);

    When(x => x.ExpiresOn.HasValue, () => RuleFor(x => x.ExpiresOn!.Value).Must(x => x.AsUniversalTime() > DateTime.UtcNow)
      .WithErrorCode("FutureValidator")
      .WithMessage("'{PropertyName}' must be a date and time set in the future.")); // TODO(fpion): refactor
    When(x => x.MaximumAttempts.HasValue, () => RuleFor(x => x.MaximumAttempts!.Value).GreaterThan(0)); // TODO(fpion): refactor

    RuleFor(x => x.CustomAttributes).CustomAttributes();
  }
}
