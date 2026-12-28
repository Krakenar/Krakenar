using FluentValidation;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

public sealed class MailgunSettingsValidator : AbstractValidator<IMailgunSettings>
{
  private const int MaximumLength = byte.MaxValue;

  public MailgunSettingsValidator()
  {
    RuleFor(x => x.ApiKey).NotEmpty().MaximumLength(MaximumLength);
    RuleFor(x => x.DomainName).NotEmpty().MaximumLength(MaximumLength);
  }
}
