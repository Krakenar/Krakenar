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

    // TODO(fpion): User with 3 other null; or Email XOR Phone, with optional display name.
  }
}
