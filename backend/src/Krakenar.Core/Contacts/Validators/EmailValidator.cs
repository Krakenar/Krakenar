using FluentValidation;
using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Contacts.Validators;

public sealed class EmailValidator : AbstractValidator<IEmail>
{
  public EmailValidator()
  {
    RuleFor(x => x.Address).NotEmpty().MaximumLength(Email.MaximumLength).EmailAddress();
  }
}
