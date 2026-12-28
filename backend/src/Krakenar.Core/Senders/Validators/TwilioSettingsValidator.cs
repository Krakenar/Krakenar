using FluentValidation;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

public sealed class TwilioSettingsValidator : AbstractValidator<ITwilioSettings>
{
  private const int MaximumLength = byte.MaxValue;

  public TwilioSettingsValidator()
  {
    RuleFor(x => x.AccountSid).NotEmpty().MaximumLength(MaximumLength);
    RuleFor(x => x.AuthenticationToken).NotEmpty().MaximumLength(MaximumLength);
  }
}
