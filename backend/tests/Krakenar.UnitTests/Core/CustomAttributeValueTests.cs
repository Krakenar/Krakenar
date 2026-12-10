using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class CustomAttributeValueTests
{
  [Fact(DisplayName = "Constructor: it should trim the value and support value equality.")]
  public void Given_ValidValue_When_Constructed_Then_TrimmedAndEqual()
  {
    CustomAttributeValue left = new("  hello  ");
    CustomAttributeValue right = new("hello");
    CustomAttributeValue other = new("world");

    Assert.Equal("hello", left.Value);
    Assert.Equal("hello", left.ToString());
    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left, other);
  }

  [Theory(DisplayName = "Constructor: it should throw ValidationException when the value is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyOrWhitespace_When_Constructed_Then_ValidationException(string value)
  {
    Assert.Throws<ValidationException>(() => new CustomAttributeValue(value));
  }
}
