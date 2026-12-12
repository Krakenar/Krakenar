using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages.Validators;

public sealed class RecipientValidator : AbstractValidator<RecipientPayload>
{
  public RecipientValidator()
  {
    RuleFor(x => x.Type).IsInEnum();

    When(x => x.Email is not null, () => RuleFor(x => x.Email!).SetValidator(new EmailValidator()));
    When(x => x.Phone is not null, () => RuleFor(x => x.Phone!).SetValidator(new PhoneValidator()));
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());

    When(x => !string.IsNullOrWhiteSpace(x.User), () =>
    {
      RuleFor(x => x.Email).Null();
      RuleFor(x => x.Phone).Null();
      RuleFor(x => x.DisplayName).Null();
    }).Otherwise(() => RuleFor(x => x).Must(recipient => recipient.Email is not null ^ recipient.Phone is not null)
      .WithErrorCode("RecipientValidator")
      .WithMessage(r => $"Exactly one of {nameof(r.Email)} or {nameof(r.Phone)} must be specified when {nameof(r.User)} is not specified."));
  }
}
