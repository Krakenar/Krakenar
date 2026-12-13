using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;

namespace Krakenar.Core.Passwords.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class ValidateOneTimePasswordValidatorTests
{
  private readonly ValidateOneTimePasswordValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a non-empty password.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new ValidateOneTimePasswordPayload("123456")).IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when Password is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyPassword_When_Validate_Then_NotEmptyValidator(string password)
  {
    ValidationResult result = _validator.Validate(new ValidateOneTimePasswordPayload(password));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ValidateOneTimePasswordPayload.Password) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when a custom attribute value is empty.")]
  public void Given_InvalidCustomAttribute_When_Validate_Then_Invalid()
  {
    ValidateOneTimePasswordPayload payload = new("123456")
    {
      CustomAttributes = [new CustomAttributeDto("valid_key", "")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName == "CustomAttributes[0].Value");
  }
}