using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class TimeZoneValidatorTests
{
  private readonly ValidationContext<TimeZoneValidatorTests> _context;
  private readonly TimeZoneValidator<TimeZoneValidatorTests> _validator = new();

  public TimeZoneValidatorTests()
  {
    _context = new ValidationContext<TimeZoneValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' must correspond to a valid tz database entry ID.",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Theory(DisplayName = "IsValid: it should return false when the value is not a tz database entry.")]
  [InlineData("")]
  [InlineData("Mars/Phobos")]
  [InlineData("  America/Toronto  ")]
  public void Given_Invalid_When_IsValid_Then_FalseReturned(string value)
  {
    Assert.False(_validator.IsValid(_context, value));
  }

  [Theory(DisplayName = "IsValid: it should return true when the value is a tz database entry.")]
  [InlineData("UTC")]
  [InlineData("America/Toronto")]
  public void Given_TimeZone_When_IsValid_Then_TrueReturned(string value)
  {
    Assert.True(_validator.IsValid(_context, value));
  }

  [Fact(DisplayName = "IsValid: it should reject a null value.")]
  public void Given_Null_When_IsValid_Then_FalseReturned()
  {
    Assert.False(_validator.IsValid(_context, null!));
  }
}
