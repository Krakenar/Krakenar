using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class IdentifierValidatorTests
{
  private readonly ValidationContext<IdentifierValidatorTests> _context;
  private readonly IdentifierValidator<IdentifierValidatorTests> _validator = new();

  public IdentifierValidatorTests()
  {
    _context = new ValidationContext<IdentifierValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' may only contain letters, digits and underscores (_), and must not start with a digit.",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Theory(DisplayName = "IsValid: it should return false when the value is not a valid identifier.")]
  [InlineData("    ")]
  [InlineData("1")]
  [InlineData("123_test")]
  [InlineData("test123!")]
  [InlineData("test-name")]
  [InlineData("test name")]
  public void Given_Invalid_When_IsValid_Then_FalseReturned(string value)
  {
    Assert.False(_validator.IsValid(_context, value));
  }

  [Theory(DisplayName = "IsValid: it should return true when the value is a valid identifier.")]
  [InlineData("")]
  [InlineData("_")]
  [InlineData("a")]
  [InlineData("_1")]
  [InlineData("_test")]
  [InlineData("test_123")]
  [InlineData("café")]
  public void Given_Identifier_When_IsValid_Then_TrueReturned(string value)
  {
    Assert.True(_validator.IsValid(_context, value));
  }

  [Fact(DisplayName = "IsValid: it should accept a null value as empty.")]
  public void Given_Null_When_IsValid_Then_TrueReturned()
  {
    Assert.True(_validator.IsValid(_context, null!));
  }
}
