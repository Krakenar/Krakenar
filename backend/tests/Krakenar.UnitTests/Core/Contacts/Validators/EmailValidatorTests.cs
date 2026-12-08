using FluentValidation.Results;
using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Contacts.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class EmailValidatorTests
{
  private readonly EmailValidator _validator = new();

  [Fact(DisplayName = "It should accept an email address.")]
  public void Given_Email_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new EmailPayload("ada@example.com")).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty or invalid address.")]
  public void Given_Invalid_When_Validate_Then_Errors()
  {
    ValidationResult empty = _validator.Validate(new EmailPayload(" "));
    ValidationResult invalid = _validator.Validate(new EmailPayload("aa@@bb..cc"));

    Assert.Contains(empty.Errors, error => error.PropertyName == "Address" && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(invalid.Errors, error => error.PropertyName == "Address" && error.ErrorCode == "EmailValidator");
  }
}
