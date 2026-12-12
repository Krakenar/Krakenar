using FluentValidation;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Senders.Validators;

public sealed class UpdateSenderValidator : AbstractValidator<UpdateSenderPayload>
{
  public UpdateSenderValidator()
  {
    When(x => x.Email is not null, () => RuleFor(x => x.Email!).SetValidator(new EmailValidator()));
    When(x => x.Phone is not null, () => RuleFor(x => x.Phone!).SetValidator(new PhoneValidator()));
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName?.Value), () => RuleFor(x => x.DisplayName!.Value!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description?.Value), () => RuleFor(x => x.Description!.Value!).Description());

    When(x => x.Mailgun is not null, () => RuleFor(x => x.Mailgun!).SetValidator(new MailgunSettingsValidator()));
    When(x => x.SendGrid is not null, () => RuleFor(x => x.SendGrid!).SetValidator(new SendGridSettingsValidator()));
    When(x => x.SmtpProvider is not null, () => RuleFor(x => x.SmtpProvider!).SetValidator(new SmtpProviderSettingsValidator()));
    When(x => x.Twilio is not null, () => RuleFor(x => x.Twilio!).SetValidator(new TwilioSettingsValidator()));
  }

  public UpdateSenderValidator(Sender sender)
  {
    switch (sender.Kind)
    {
      case SenderKind.Email:
      case SenderKind.Phone:
        break;
      default:
        throw new SenderKindNotSupportedException(sender.Kind);
    }
    if (sender.Kind != SenderKind.Email)
    {
      RuleFor(x => x.Email).Null();
    }
    if (sender.Kind != SenderKind.Phone)
    {
      RuleFor(x => x.Phone).Null();
    }

    switch (sender.Provider)
    {
      case SenderProvider.Mailgun:
      case SenderProvider.SendGrid:
      case SenderProvider.SmtpProvider:
      case SenderProvider.Twilio:
        break;
      default:
        throw new SenderProviderNotSupportedException(sender.Provider);
    }
    if (sender.Provider != SenderProvider.Mailgun)
    {
      RuleFor(x => x.Mailgun).Null();
    }
    if (sender.Provider != SenderProvider.SendGrid)
    {
      RuleFor(x => x.SendGrid).Null();
    }
    if (sender.Provider != SenderProvider.SmtpProvider)
    {
      RuleFor(x => x.SmtpProvider).Null();
    }
    if (sender.Provider != SenderProvider.Twilio)
    {
      RuleFor(x => x.Twilio).Null();
    }
  }
}
