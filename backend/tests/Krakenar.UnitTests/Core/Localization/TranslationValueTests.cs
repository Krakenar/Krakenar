using FluentValidation;

namespace Krakenar.Core.Localization;

[Trait(Traits.Category, Categories.Unit)]
public class TranslationValueTests
{
  [Theory(DisplayName = "ctor: it should throw ValidationException when the value is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyOrWhitespace_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new TranslationValue(value));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(TranslationValue.Value) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "ctor: it should trim and store a valid translation value.")]
  public void Given_ValidValue_When_ctor_Then_TrimmedAndStored()
  {
    TranslationValue translation = new("  Hello, world!  ");

    Assert.Equal("Hello, world!", translation.Value);
    Assert.Equal("Hello, world!", translation.ToString());
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is null, empty, or whitespace.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_NullOrWhitespace_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(TranslationValue.TryCreate(value));
  }

  [Fact(DisplayName = "TryCreate: it should return a trimmed TranslationValue when the value is non-empty.")]
  public void Given_NonEmptyValue_When_TryCreate_Then_TranslationValue()
  {
    TranslationValue? result = TranslationValue.TryCreate("  Bonjour  ");

    Assert.NotNull(result);
    Assert.Equal("Bonjour", result.Value);
  }

  [Fact(DisplayName = "Equals & GetHashCode: it should compare translation values by value.")]
  public void Given_TranslationValues_When_Equals_Then_ComparedByValue()
  {
    TranslationValue first = new("Hello");
    TranslationValue same = new("  Hello  ");
    TranslationValue other = new("Bonjour");

    Assert.Equal(first, same);
    Assert.Equal(first.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(first, other);
    Assert.False(first.Equals(null));
  }
}
