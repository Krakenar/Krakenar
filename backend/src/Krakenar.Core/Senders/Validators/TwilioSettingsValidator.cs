using FluentValidation;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

public sealed class TwilioSettingsValidator : AbstractValidator<ITwilioSettings>
{
  public TwilioSettingsValidator()
  {
    RuleFor(x => x.AccountSid).NotEmpty();
    RuleFor(x => x.AuthenticationToken).NotEmpty();
  }
}
