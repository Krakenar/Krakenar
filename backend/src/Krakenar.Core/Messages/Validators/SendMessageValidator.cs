using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages.Validators;

public sealed class SendMessageValidator : AbstractValidator<SendMessagePayload>
{
  public SendMessageValidator()
  {
    RuleFor(x => x.Sender).NotEmpty().MaximumLength(UniqueName.MaximumLength).Must(BeAValidSender)
      .WithErrorCode("SenderValidator")
      .WithMessage("The sender must be a valid identifier or sender kind.");
    RuleFor(x => x.Recipients).Must(recipients => recipients.Any(recipient => recipient.Type == RecipientType.To))
      .WithErrorCode("RecipientsValidator")
      .WithMessage($"'{{PropertyName}}' must contain at least one {nameof(RecipientType.To)} recipient.");
    RuleForEach(x => x.Recipients).SetValidator(new RecipientValidator());

    RuleFor(x => x.Template).NotEmpty().MaximumLength(UniqueName.MaximumLength);

    When(x => !string.IsNullOrWhiteSpace(x.Locale), () => RuleFor(x => x.Locale!).Locale());

    RuleForEach(x => x.Variables).SetValidator(new VariableValidator());
  }

  private static bool BeAValidSender(string sender)
    => Guid.TryParse(sender, out _) || (Enum.TryParse(sender, ignoreCase: true, out SenderKind kind) && Enum.IsDefined(kind));
}
