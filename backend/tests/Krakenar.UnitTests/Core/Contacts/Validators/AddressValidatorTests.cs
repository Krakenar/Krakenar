using FluentValidation.Results;
using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Contacts.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class AddressValidatorTests
{
  private readonly AddressValidator _validator = new();

  [Fact(DisplayName = "It should accept a complete address.")]
  public void Given_Address_When_Validate_Then_Valid()
  {
    AddressPayload payload = new("1 Main", "Town", "CA", "H0H 0H0", "QC");

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept an address without a region or a postal code.")]
  public void Given_OptionalMissing_When_Validate_Then_Valid()
  {
    AddressPayload payload = new("1 Main", "Town", "FR");

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an invalid street, locality and country.")]
  public void Given_Invalid_When_Validate_Then_Errors()
  {
    AddressPayload payload = new(" ", " ", "ZZ");

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Street) && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Locality) && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Country) && error.ErrorCode == "CountryCodeValidator");
  }
}
