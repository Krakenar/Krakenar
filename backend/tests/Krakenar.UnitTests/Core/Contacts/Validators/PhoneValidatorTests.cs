using FluentValidation.Results;
using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Contacts.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class PhoneValidatorTests
{
  private readonly PhoneValidator _validator = new();

  [Fact(DisplayName = "It should accept a valid phone number.")]
  public void Given_Phone_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new PhonePayload("(514) 845-4636", "CA", "123")).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty number and an invalid phone.")]
  public void Given_Invalid_When_Validate_Then_Errors()
  {
    ValidationResult empty = _validator.Validate(new PhonePayload(" "));
    ValidationResult invalid = _validator.Validate(new PhonePayload("not-a-phone", "CA"));

    Assert.Contains(empty.Errors, error => error.PropertyName == "Number" && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(invalid.Errors, error => error.ErrorCode == "PhoneValidator");
  }

  [Fact(DisplayName = "It should reject a country code whose length is not two.")]
  public void Given_InvalidCountryCode_When_Validate_Then_ExactLengthValidator()
  {
    ValidationResult result = _validator.Validate(new PhonePayload("+15148454636", "C"));

    Assert.Contains(result.Errors, error => error.PropertyName == "CountryCode" && error.ErrorCode == "ExactLengthValidator");
  }
}
