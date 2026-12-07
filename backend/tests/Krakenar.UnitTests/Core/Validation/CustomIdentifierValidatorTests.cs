using Krakenar.Contracts;
using ValidationResult = FluentValidation.Results.ValidationResult;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class CustomIdentifierValidatorTests
{
  private readonly CustomIdentifierValidator _validator = new();

  [Fact(DisplayName = "It should accept an identifier key and a value.")]
  public void Given_Identifier_When_Validate_Then_Valid()
  {
    ValidationResult result = _validator.Validate(new CustomIdentifierDto("Google", "123"));

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "It should accept a key and a value at the maximum length.")]
  public void Given_MaximumLength_When_Validate_Then_Valid()
  {
    string key = "k" + new string('a', byte.MaxValue - 1);
    string value = new string('b', byte.MaxValue);

    Assert.True(_validator.Validate(new CustomIdentifierDto(key, value)).IsValid);
  }

  [Theory(DisplayName = "It should reject an empty key, an invalid key, an empty value and a value that is too long.")]
  [InlineData("", "123", "NotEmptyValidator", "Key")]
  [InlineData("   ", "123", "NotEmptyValidator", "Key")]
  [InlineData("123_invalid", "123", "IdentifierValidator", "Key")]
  [InlineData("google-id", "123", "IdentifierValidator", "Key")]
  [InlineData("Google", "", "NotEmptyValidator", "Value")]
  [InlineData("Google", "   ", "NotEmptyValidator", "Value")]
  public void Given_InvalidIdentifier_When_Validate_Then_Invalid(string key, string value, string errorCode, string propertyName)
  {
    ValidationResult result = _validator.Validate(new CustomIdentifierDto(key, value));

    Assert.Contains(result.Errors, error => error.ErrorCode == errorCode && error.PropertyName == propertyName);
  }

  [Fact(DisplayName = "It should reject a value that is longer than 255 characters.")]
  public void Given_LongValue_When_Validate_Then_MaximumLengthValidator()
  {
    ValidationResult result = _validator.Validate(new CustomIdentifierDto("Google", new string('a', byte.MaxValue + 1)));

    Assert.Contains(result.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Value");
  }
}
