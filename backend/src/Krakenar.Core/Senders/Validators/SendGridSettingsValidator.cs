using FluentValidation;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

public sealed class SendGridSettingsValidator : AbstractValidator<ISendGridSettings>
{
  private const int MaximumLength = byte.MaxValue;

  public SendGridSettingsValidator(bool encrypted = false)
  {
    RuleFor(x => x.ApiKey).NotEmpty().MaximumLength(encrypted ? MaximumLength * 2 : MaximumLength);
  }
}
