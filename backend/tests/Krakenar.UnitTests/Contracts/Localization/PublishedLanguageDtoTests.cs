using Krakenar.Contracts.Localization;

namespace Krakenar.Contracts.Localization;

[Trait(Traits.Category, Categories.Unit)]
public class PublishedLanguageDtoTests
{
  [Fact(DisplayName = "Equals: it should compare published languages by identifier.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    Guid id = Guid.NewGuid();
    PublishedLanguageDto left = new() { Id = id, Locale = new LocaleDto("en") };
    PublishedLanguageDto right = new() { Id = id, Locale = new LocaleDto("fr") };

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Equal(id.GetHashCode(), left.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should distinguish published languages with different identifiers.")]
  public void Given_DifferentId_When_Equals_Then_False()
  {
    PublishedLanguageDto left = new() { Id = Guid.NewGuid() };
    PublishedLanguageDto right = new() { Id = Guid.NewGuid() };

    Assert.False(left.Equals(right));
  }

  [Fact(DisplayName = "Equals: it should return false for null and other types.")]
  public void Given_OtherObject_When_Equals_Then_False()
  {
    PublishedLanguageDto language = new() { Id = Guid.NewGuid() };

    Assert.False(language.Equals(null));
    Assert.False(language.Equals("en"));
    Assert.False(language.Equals(new LanguageDto { Id = language.Id }));
  }

  [Fact(DisplayName = "ToString: it should include the locale display name and code.")]
  public void Given_Locale_When_ToString_Then_LocaleIncluded()
  {
    Guid id = Guid.NewGuid();
    LocaleDto locale = new("en");
    PublishedLanguageDto language = new() { Id = id, Locale = locale };

    Assert.Contains(locale.DisplayName, language.ToString());
    Assert.Contains($"({locale.Code})", language.ToString());
    Assert.Contains($"Id={id}", language.ToString());
  }

  [Fact(DisplayName = "ctor: it should use an empty locale by default.")]
  public void Given_DefaultConstructor_When_Constructed_Then_EmptyLocale()
  {
    PublishedLanguageDto language = new();

    Assert.Equal(Guid.Empty, language.Id);
    Assert.False(language.IsDefault);
    Assert.Equal(string.Empty, language.Locale.Code);
  }
}
