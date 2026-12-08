using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class IdentifierTests
{
  [Fact(DisplayName = "It should trim the value.")]
  public void Given_PaddedValue_When_ctor_Then_Trimmed()
  {
    Identifier identifier = new("  key  ");

    Assert.Equal("key", identifier.Value);
    Assert.Equal("key", identifier.ToString());
  }

  [Fact(DisplayName = "It should compare the trimmed value.")]
  public void Given_SameValue_When_Equals_Then_Equal()
  {
    Identifier left = new("key");
    Identifier right = new("  key  ");
    Identifier other = new("other");

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left, other);
    Assert.False(left.Equals("key"));
    Assert.False(left.Equals(null));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(Identifier.TryCreate(value));
  }

  [Theory(DisplayName = "It should reject a value that is not an identifier.")]
  [InlineData("1key")]
  [InlineData("key-name")]
  [InlineData("key name")]
  public void Given_Invalid_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Identifier(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "IdentifierValidator");
  }

  [Fact(DisplayName = "It should reject a value longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = "a" + new string('b', Identifier.MaximumLength);

    ValidationException exception = Assert.Throws<ValidationException>(() => new Identifier(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}
