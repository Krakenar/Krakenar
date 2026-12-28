using FluentValidation;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

public sealed class MailgunSettingsValidator : AbstractValidator<IMailgunSettings>
{
  private const int MaximumLength = byte.MaxValue;

  public MailgunSettingsValidator(bool encrypted = false)
  {
    RuleFor(x => x.ApiKey).NotEmpty().MaximumLength(encrypted ? MaximumLength * 2 : MaximumLength);
    RuleFor(x => x.DomainName).NotEmpty().MaximumLength(MaximumLength);
  }
}
