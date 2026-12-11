using FluentValidation;

namespace Krakenar.Core.Tokens;

[Trait(Traits.Category, Categories.Unit)]
public class SigningKeyTests
{
  [Theory(DisplayName = "ctor: it should throw ValidationException when the value is empty, whitespace, or shorter than MinimumLength.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("too-short")]
  public void Given_InvalidValue_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new SigningKey(value));
    Assert.NotEmpty(exception.Errors);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when the trimmed value is one character under MinimumLength.")]
  public void Given_OneCharBelowMinimumLength_When_ctor_Then_ValidationException()
  {
    string value = new('a', SigningKey.MinimumLength - 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new SigningKey($"  {value}  "));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SigningKey.Value) && e.ErrorCode == "MinimumLengthValidator");
  }

  [Fact(DisplayName = "ctor: it should trim and accept values at MinimumLength and longer than MaximumLength (encrypted keys).")]
  public void Given_ValidAndLongValues_When_ctor_Then_TrimmedAndStored()
  {
    string atMin = new('a', SigningKey.MinimumLength);
    string overMax = new('b', SigningKey.MaximumLength + 32);

    SigningKey minKey = new($"  {atMin}  ");
    SigningKey longKey = new(overMax);

    Assert.Equal(atMin, minKey.Value);
    Assert.Equal(atMin, minKey.ToString());
    Assert.Equal(overMax, longKey.Value);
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
