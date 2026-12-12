using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages.Validators;

public sealed class SendMessageValidator : AbstractValidator<SendMessagePayload>
{
  public SendMessageValidator()
  {
    RuleFor(x => x.Sender).NotEmpty().Must(BeAValidSender)
      .WithErrorCode("SenderValidator")
      .WithMessage("");
    RuleFor(x => x.Template).NotEmpty();

    // TODO(fpion): Recipients
    RuleForEach(x => x.Recipients).SetValidator(new RecipientValidator());

    When(x => !string.IsNullOrWhiteSpace(x.Locale), () => RuleFor(x => x.Locale!).Locale());

    // TODO(fpion): Unique Variables
    RuleForEach(x => x.Variables).SetValidator(new VariableValidator());
  }

  private static bool BeAValidSender(string sender)
    => Guid.TryParse(sender, out _) || (Enum.TryParse(sender, ignoreCase: true, out SenderKind kind) && Enum.IsDefined(kind));
}
