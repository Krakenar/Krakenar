using FluentValidation;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Senders.Validators;

public sealed class CreateOrReplaceSenderValidator : AbstractValidator<CreateOrReplaceSenderPayload>
{
  public CreateOrReplaceSenderValidator()
  {
    When(x => x.Email is not null, () => RuleFor(x => x.Email!).SetValidator(new EmailValidator()));
    When(x => x.Phone is not null, () => RuleFor(x => x.Phone!).SetValidator(new PhoneValidator()));
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description), () => RuleFor(x => x.Description!).Description());

    When(x => x.Mailgun is not null, () => RuleFor(x => x.Mailgun!).SetValidator(new MailgunSettingsValidator()));
    When(x => x.SendGrid is not null, () => RuleFor(x => x.SendGrid!).SetValidator(new SendGridSettingsValidator()));
    When(x => x.SmtpProvider is not null, () => RuleFor(x => x.SmtpProvider!).SetValidator(new SmtpProviderSettingsValidator()));
    When(x => x.Twilio is not null, () => RuleFor(x => x.Twilio!).SetValidator(new TwilioSettingsValidator()));

    RuleFor(x => x).Must(HaveASingleKind)
      .WithErrorCode("SenderKindValidator")
      .WithMessage(p => $"Exactly one sender kind must be specified: {nameof(p.Email)} or {nameof(p.Phone)}.");
    RuleFor(x => x).Must(HaveASingleProvider)
      .WithErrorCode("SenderProviderValidator")
      .WithMessage(p => $"Exactly one sender provider must be specified: {nameof(p.Mailgun)}, {nameof(p.SendGrid)}, {nameof(p.SmtpProvider)}, {nameof(p.Twilio)}.");
    // TODO(fpion): Kind & Provider Compatibility
  }

  public CreateOrReplaceSenderValidator(Sender sender)
  {
    switch (sender.Kind)
    {
      case SenderKind.Email:
        RuleFor(x => x.Email).NotNull();
        RuleFor(x => x.Phone).Null();
        break;
      case SenderKind.Phone:
        RuleFor(x => x.Email).Null();
        RuleFor(x => x.Phone).NotNull();
        break;
        throw new SenderKindNotSupportedException(sender.Kind);
    }

    switch (sender.Provider)
    {
      case SenderProvider.Mailgun:
        RuleFor(x => x.Mailgun).NotNull();
        break;
      case SenderProvider.SendGrid:
        RuleFor(x => x.SendGrid).NotNull();
        break;
      case SenderProvider.SmtpProvider:
        RuleFor(x => x.SmtpProvider).NotNull();
        break;
      case SenderProvider.Twilio:
        RuleFor(x => x.Twilio).NotNull();
        break;
      default:
        throw new SenderProviderNotSupportedException(sender.Provider);
    }
  }

  private static bool HaveASingleKind(CreateOrReplaceSenderPayload payload) => payload.Email is not null ^ payload.Phone is not null;
  private static bool HaveASingleProvider(CreateOrReplaceSenderPayload payload)
    => ((payload.Mailgun is null ? 0 : 1) + (payload.SendGrid is null ? 0 : 1) + (payload.SmtpProvider is null ? 0 : 1) + (payload.Twilio is null ? 0 : 1)) == 1;
}
