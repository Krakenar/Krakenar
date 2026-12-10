using Krakenar.Contracts.Users;

namespace Krakenar.Core.Users.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SaveUserIdentifierValidatorTests
{
  private readonly SaveUserIdentifierValidator _validator = new();

  [Fact(DisplayName = "It should accept a valid identifier value.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    var result = _validator.Validate(new SaveUserIdentifierPayload("user-123"));

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "It should accept a value at the exact maximum length.")]
  public void Given_MaximumLength_When_Validate_Then_Valid()
  {
    var result = _validator.Validate(new SaveUserIdentifierPayload(new string('a', CustomIdentifierValue.MaximumLength)));

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "It should reject an empty or whitespace value.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyOrWhitespace_When_Validate_Then_Invalid(string value)
  {
    var result = _validator.Validate(new SaveUserIdentifierPayload(value));

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SaveUserIdentifierPayload.Value));
  }

  [Fact(DisplayName = "It should reject a value exceeding the maximum length.")]
  public void Given_TooLong_When_Validate_Then_Invalid()
  {
    var result = _validator.Validate(new SaveUserIdentifierPayload(new string('a', CustomIdentifierValue.MaximumLength + 1)));

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SaveUserIdentifierPayload.Value) && e.ErrorCode == "MaximumLengthValidator");
  }
}
