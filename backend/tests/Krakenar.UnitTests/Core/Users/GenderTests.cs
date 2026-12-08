using FluentValidation;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class GenderTests
{
  [Fact(DisplayName = "It should lowercase a known value and keep an unknown value.")]
  public void Given_Value_When_ctor_Then_Formatted()
  {
    Gender female = new("  FEMALE  ");
    Gender other = new("  Other  ");

    Assert.Equal("female", female.Value);
    Assert.Equal("Other", other.Value);
    Assert.True(Gender.IsKnown("FEMALE"));
    Assert.True(Gender.IsKnown("  male  "));
    Assert.False(Gender.IsKnown("Other"));
    Assert.Contains("female", Gender.KnownValues);
    Assert.Contains("male", Gender.KnownValues);
  }

  [Fact(DisplayName = "It should compare the formatted value.")]
  public void Given_SameKnownValue_When_Equals_Then_Equal()
  {
    Gender left = new("Female");
    Gender right = Gender.TryCreate(" female ")!;

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Equal("female", left.ToString());
    Assert.NotEqual(left, new Gender("male"));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(Gender.TryCreate(value));
  }

  [Fact(DisplayName = "It should reject a value longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('a', Gender.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new Gender(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}
