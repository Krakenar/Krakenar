using FluentValidation;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

public sealed class SmtpProviderSettingsValidator : AbstractValidator<ISmtpProviderSettings>
{
  private const int MaximumLength = byte.MaxValue;
  private const int PasswordMaximumLength = 1024;

  public SmtpProviderSettingsValidator(bool encrypted = false)
  {
    RuleFor(x => x.Host).NotEmpty().MaximumLength(MaximumLength);
    RuleFor(x => x.Security).IsInEnum();
    RuleFor(x => x.Username).NotEmpty().MaximumLength(MaximumLength);
    RuleFor(x => x.Password).NotEmpty().MaximumLength(encrypted ? PasswordMaximumLength * 2 : PasswordMaximumLength);
  }
}
