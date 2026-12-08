using FluentValidation;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Contacts.Validators;

public sealed class AddressValidator : AbstractValidator<IAddress>
{
  public AddressValidator()
  {
    RuleFor(x => x.Street).NotEmpty().MaximumLength(Address.MaximumLength);
    RuleFor(x => x.Locality).NotEmpty().MaximumLength(Address.MaximumLength);
    When(x => !string.IsNullOrWhiteSpace(x.Region), () => RuleFor(x => x.Region!).NotEmpty().MaximumLength(Address.MaximumLength));
    When(x => !string.IsNullOrWhiteSpace(x.PostalCode), () => RuleFor(x => x.PostalCode!).NotEmpty().MaximumLength(Address.PostalCodeMaximumLength));
    RuleFor(x => x.Country).NotEmpty().Length(Address.CountryCodeLength).SetValidator(new CountryCodeValidator<IAddress>());
  }
}
