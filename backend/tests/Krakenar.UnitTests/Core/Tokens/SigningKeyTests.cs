using FluentValidation;

namespace Krakenar.Core.Tokens;

[Trait(Traits.Category, Categories.Unit)]
public class SigningKeyTests
{
  [Theory(DisplayName = "ctor: it should throw ValidationException when the value is invalid.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("too-short")]
  public void Given_InvalidValue_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new SigningKey(value));
    Assert.NotEmpty(exception.Errors);
  }

  [Fact(DisplayName = "ctor: it should trim and store a valid signing key.")]
  public void Given_ValidValue_When_ctor_Then_TrimmedAndStored()
  {
    string value = new('a', SigningKey.MinimumLength);
    SigningKey key = new($"  {value}  ");

    Assert.Equal(value, key.Value);
    Assert.Equal(value, key.ToString());
  }

  [Fact(DisplayName = "Equals & GetHashCode: it should compare signing keys by value.")]
  public void Given_SigningKeys_When_Equals_Then_ComparedByValue()
  {
    string value1 = new('a', SigningKey.MinimumLength);
    string value2 = new('b', SigningKey.MinimumLength);

    SigningKey key1 = new(value1);
    SigningKey key1Copy = new(value1);
    SigningKey key2 = new(value2);

    Assert.Equal(key1, key1Copy);
    Assert.Equal(key1.GetHashCode(), key1Copy.GetHashCode());
    Assert.NotEqual(key1, key2);
    Assert.False(key1.Equals(null));
  }
}
