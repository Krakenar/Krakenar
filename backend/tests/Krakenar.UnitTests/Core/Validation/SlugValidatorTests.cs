using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class SlugValidatorTests
{
  private readonly ValidationContext<SlugValidatorTests> _context;
  private readonly SlugValidator<SlugValidatorTests> _validator = new();

  public SlugValidatorTests()
  {
    _context = new ValidationContext<SlugValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' must be composed of non-empty alphanumeric words separated by hyphens (-).",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Theory(DisplayName = "IsValid: it should return false when the value is not a valid slug.")]
  [InlineData("")]
  [InlineData("    ")]
  [InlineData("-")]
  [InlineData("-test")]
  [InlineData("test-")]
  [InlineData("hello--world")]
  [InlineData("hello_world")]
  [InlineData(" test ")]
  [InlineData("test123!")]
  public void Given_Invalid_When_IsValid_Then_FalseReturned(string value)
  {
    Assert.False(_validator.IsValid(_context, value));
  }

  [Theory(DisplayName = "IsValid: it should return true when the value is a valid slug.")]
  [InlineData("a")]
  [InlineData("123")]
  [InlineData("test")]
  [InlineData("Hello-World")]
  [InlineData("hello-world-123")]
  [InlineData("café")]
  public void Given_Slug_When_IsValid_Then_TrueReturned(string value)
  {
    Assert.True(_validator.IsValid(_context, value));
  }
}
