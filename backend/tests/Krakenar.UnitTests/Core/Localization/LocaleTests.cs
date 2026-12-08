using FluentValidation;

namespace Krakenar.Core.Localization;

[Trait(Traits.Category, Categories.Unit)]
public class LocaleTests
{
  [Fact(DisplayName = "It should trim the code and compare locales by that code.")]
  public void Given_PaddedCode_When_ctor_Then_Trimmed()
  {
    Locale locale = new("  fr-CA  ");
    Locale same = Locale.TryCreate("fr-CA")!;
    Locale fromCulture = new(CultureInfo.GetCultureInfo("fr-CA"));

    Assert.Equal("fr-CA", locale.Code);
    Assert.Equal("fr-CA", locale.Culture.Name);
    Assert.Equal(locale, same);
    Assert.Equal(locale, fromCulture);
    Assert.Equal(locale.GetHashCode(), same.GetHashCode());
    Assert.Equal($"{locale.Culture.DisplayName} (fr-CA)", locale.ToString());
    Assert.False(locale.Equals("fr-CA"));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(Locale.TryCreate(value));
  }

  [Fact(DisplayName = "It should reject the invariant culture.")]
  public void Given_InvariantCulture_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Locale(CultureInfo.InvariantCulture));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "LocaleValidator");
  }

  [Fact(DisplayName = "It should reject a code that is not a culture.")]
  public void Given_UnknownCode_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Locale("not-a-locale"));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "LocaleValidator");
  }

  [Fact(DisplayName = "It should reject a code longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('a', Locale.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new Locale(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}
