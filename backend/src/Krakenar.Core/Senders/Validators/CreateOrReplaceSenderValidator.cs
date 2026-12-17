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

    RuleFor(x => x).Must(payload => GetKind(payload).HasValue)
      .WithErrorCode("SenderKindValidator")
      .WithMessage($"Exactly one sender kind must be specified: {nameof(CreateOrReplaceSenderPayload.Email)} or {nameof(CreateOrReplaceSenderPayload.Phone)}.");
    RuleFor(x => x).Must(payload => GetProvider(payload).HasValue)
      .WithErrorCode("SenderProviderValidator")
      .WithMessage($"Exactly one sender provider must be specified: {nameof(CreateOrReplaceSenderPayload.Mailgun)}, {nameof(CreateOrReplaceSenderPayload.SendGrid)}, {nameof(CreateOrReplaceSenderPayload.SmtpProvider)}, {nameof(CreateOrReplaceSenderPayload.Twilio)}.");
    RuleFor(x => x).Must(HaveCompatibleKindAndProvider)
      .WithErrorCode("SenderValidator")
      .WithMessage("The sender kind and provider must be compatible.");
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

  private static SenderKind? GetKind(CreateOrReplaceSenderPayload payload)
  {
    List<SenderKind> kinds = new(capacity: 2);
    if (payload.Email is not null)
    {
      kinds.Add(SenderKind.Email);
    }
    if (payload.Phone is not null)
    {
      kinds.Add(SenderKind.Phone);
    }
    return kinds.Count == 1 ? kinds.Single() : null;
  }
  private static SenderProvider? GetProvider(CreateOrReplaceSenderPayload payload)
  {
    List<SenderProvider> providers = new(capacity: 4);
    if (payload.Mailgun is not null)
    {
      providers.Add(SenderProvider.Mailgun);
    }
    if (payload.SendGrid is not null)
    {
      providers.Add(SenderProvider.SendGrid);
    }
    if (payload.SmtpProvider is not null)
    {
      providers.Add(SenderProvider.SmtpProvider);
    }
    if (payload.Twilio is not null)
    {
      providers.Add(SenderProvider.Twilio);
    }
    return providers.Count == 1 ? providers.Single() : null;
  }

  private static bool HaveCompatibleKindAndProvider(CreateOrReplaceSenderPayload payload)
  {
    SenderKind? kind = GetKind(payload);
    SenderProvider? provider = GetProvider(payload);
    return kind.HasValue && provider.HasValue && Sender.AreCompatible(kind.Value, provider.Value);
  }
}
