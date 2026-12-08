using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class CountryCodeValidatorTests
{
  private readonly ValidationContext<CountryCodeValidatorTests> _context;
  private readonly CountryCodeValidator<CountryCodeValidatorTests> _validator = new();

  public CountryCodeValidatorTests()
  {
    _context = new ValidationContext<CountryCodeValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' must be a valid ISO 3166-1 alpha-2 country code.",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Theory(DisplayName = "IsValid: it should return true for an ISO 3166-1 alpha-2 country code.")]
  [InlineData("CA")]
  [InlineData("ca")]
  [InlineData("US")]
  [InlineData("fr")]
  public void Given_CountryCode_When_IsValid_Then_TrueReturned(string value)
  {
    Assert.True(_validator.IsValid(_context, value));
  }

  [Theory(DisplayName = "IsValid: it should return false when the value is not a country code.")]
  [InlineData("")]
  [InlineData("ZZ")]
  [InlineData("CAN")]
  [InlineData("C")]
  public void Given_Invalid_When_IsValid_Then_FalseReturned(string value)
  {
    Assert.False(_validator.IsValid(_context, value));
  }

  [Fact(DisplayName = "IsValid: it should reject a null value.")]
  public void Given_Null_When_IsValid_Then_FalseReturned()
  {
    Assert.False(_validator.IsValid(_context, null!));
  }
}
