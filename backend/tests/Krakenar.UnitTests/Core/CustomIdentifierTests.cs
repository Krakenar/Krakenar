using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class CustomIdentifierTests
{
  [Fact(DisplayName = "It should trim the value and compare the key and the value.")]
  public void Given_PaddedValue_When_ctor_Then_Trimmed()
  {
    CustomIdentifier identifier = new(new Identifier("  Google  "), "  123  ");
    CustomIdentifier same = new(new Identifier("Google"), "123");
    CustomIdentifier other = new(new Identifier("Google"), "456");

    Assert.Equal("Google", identifier.Key.Value);
    Assert.Equal("123", identifier.Value);
    Assert.Equal(identifier, same);
    Assert.Equal(identifier.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(identifier, other);
    Assert.Contains("Google", identifier.ToString());
    Assert.Contains("123", identifier.ToString());
  }

  [Theory(DisplayName = "It should reject an empty value.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyValue_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new CustomIdentifier(new Identifier("Google"), value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should accept a value at the maximum length.")]
  public void Given_MaximumLength_When_ctor_Then_Created()
  {
    string value = new('a', byte.MaxValue);

    CustomIdentifier identifier = new(new Identifier("Google"), value);

    Assert.Equal(value, identifier.Value);
  }

  [Fact(DisplayName = "It should reject a value longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(
      () => new CustomIdentifier(new Identifier("Google"), new string('a', byte.MaxValue + 1)));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Value");
  }

  [Theory(DisplayName = "It should reject a key that is not an identifier.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("123_invalid")]
  [InlineData("google-id")]
  public void Given_InvalidKey_When_ctor_Then_ValidationException(string key)
  {
    Assert.Throws<ValidationException>(() => new CustomIdentifier(new Identifier(key), "123"));
  }
}
