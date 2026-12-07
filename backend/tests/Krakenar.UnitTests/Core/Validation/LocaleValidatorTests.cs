using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class LocaleValidatorTests
{
  private readonly ValidationContext<LocaleValidatorTests> _context;
  private readonly LocaleValidator<LocaleValidatorTests> _validator = new();

  public LocaleValidatorTests()
  {
    _context = new ValidationContext<LocaleValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' must be a valid locale code. It cannot be the invariant culture, nor a user-defined culture.",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Theory(DisplayName = "IsValid: it should return false when the value is not a locale.")]
  [InlineData("")]
  [InlineData("    ")]
  [InlineData("not-a-locale")]
  [InlineData("fr-CA-extra-extra")]
  public void Given_Invalid_When_IsValid_Then_FalseReturned(string value)
  {
    Assert.False(_validator.IsValid(_context, value));
  }

  [Theory(DisplayName = "IsValid: it should return true when the value is a culture name.")]
  [InlineData("fr")]
  [InlineData("fr-CA")]
  [InlineData("en-US")]
  public void Given_Locale_When_IsValid_Then_TrueReturned(string value)
  {
    Assert.True(_validator.IsValid(_context, value));
  }

  [Fact(DisplayName = "IsValid: it should reject a null value.")]
  public void Given_Null_When_IsValid_Then_FalseReturned()
  {
    Assert.False(_validator.IsValid(_context, null!));
  }
}
