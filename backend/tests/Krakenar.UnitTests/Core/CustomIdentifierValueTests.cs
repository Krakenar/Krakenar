using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class CustomIdentifierValueTests
{
  [Fact(DisplayName = "Constructor: it should trim the value and support value equality.")]
  public void Given_ValidValue_When_Constructed_Then_TrimmedAndEqual()
  {
    CustomIdentifierValue left = new("  12345  ");
    CustomIdentifierValue right = new("12345");
    CustomIdentifierValue other = new("67890");

    Assert.Equal("12345", left.Value);
    Assert.Equal("12345", left.ToString());
    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left, other);
  }

  [Fact(DisplayName = "Constructor: it should accept a value at the exact maximum length.")]
  public void Given_MaximumLength_When_Constructed_Then_Succeeds()
  {
    string value = new('a', CustomIdentifierValue.MaximumLength);

    CustomIdentifierValue result = new(value);

    Assert.Equal(value, result.Value);
  }

  [Theory(DisplayName = "Constructor: it should throw ValidationException when the value is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyOrWhitespace_When_Constructed_Then_ValidationException(string value)
  {
    Assert.Throws<ValidationException>(() => new CustomIdentifierValue(value));
  }

  [Fact(DisplayName = "Constructor: it should throw ValidationException when the value exceeds the maximum length.")]
  public void Given_TooLong_When_Constructed_Then_ValidationException()
  {
    string value = new('a', CustomIdentifierValue.MaximumLength + 1);

    Assert.Throws<ValidationException>(() => new CustomIdentifierValue(value));
  }
}
