using FluentValidation;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

public sealed class MailgunSettingsValidator : AbstractValidator<IMailgunSettings>
{
  public MailgunSettingsValidator()
  {
    RuleFor(x => x.ApiKey).NotEmpty();
    RuleFor(x => x.DomainName).NotEmpty();
  }
}
