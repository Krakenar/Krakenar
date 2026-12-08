using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core.Contacts.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Users.Validators;

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserPayload>
{
  public UpdateUserValidator(IUniqueNameSettings uniqueNameSettings)
  {
    When(x => !string.IsNullOrWhiteSpace(x.UniqueName), () => RuleFor(x => x.UniqueName!).UniqueName(uniqueNameSettings));

    When(x => x.Address?.Value is not null, () => RuleFor(x => x.Address!.Value!).SetValidator(new AddressValidator()));
    When(x => x.Email?.Value is not null, () => RuleFor(x => x.Email!.Value!).SetValidator(new EmailValidator()));
    When(x => x.Phone?.Value is not null, () => RuleFor(x => x.Phone!.Value!).SetValidator(new PhoneValidator()));

    When(x => !string.IsNullOrWhiteSpace(x.FirstName?.Value), () => RuleFor(x => x.FirstName!.Value!).PersonName());
    When(x => !string.IsNullOrWhiteSpace(x.MiddleName?.Value), () => RuleFor(x => x.MiddleName!.Value!).PersonName());
    When(x => !string.IsNullOrWhiteSpace(x.LastName?.Value), () => RuleFor(x => x.LastName!.Value!).PersonName());
    When(x => !string.IsNullOrWhiteSpace(x.Nickname?.Value), () => RuleFor(x => x.Nickname!.Value!).PersonName());

    When(x => x.Birthdate?.Value.HasValue == true, () => RuleFor(x => x.Birthdate!.Value!.Value).Past());
    When(x => !string.IsNullOrWhiteSpace(x.Gender?.Value), () => RuleFor(x => x.Gender!.Value!).Gender());
    When(x => !string.IsNullOrWhiteSpace(x.Locale?.Value), () => RuleFor(x => x.Locale!.Value!).Locale());
    When(x => !string.IsNullOrWhiteSpace(x.TimeZone?.Value), () => RuleFor(x => x.TimeZone!.Value!).TimeZone());

    When(x => !string.IsNullOrWhiteSpace(x.Picture?.Value), () => RuleFor(x => x.Picture!.Value!).Url());
    When(x => !string.IsNullOrWhiteSpace(x.Profile?.Value), () => RuleFor(x => x.Profile!.Value!).Url());
    When(x => !string.IsNullOrWhiteSpace(x.Website?.Value), () => RuleFor(x => x.Website!.Value!).Url());

    When(x => x.CustomAttributes is not null, () => RuleFor(x => x.CustomAttributes!).CustomAttributes());
    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}
