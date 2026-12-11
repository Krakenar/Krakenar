using FluentValidation.Results;
using Krakenar.Contracts.Localization;

namespace Krakenar.Core.Localization.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateLanguageTranslationsValidatorTests
{
  private readonly UpdateLanguageTranslationsValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for empty or unique valid translations.")]
  public void Given_UniqueValidTranslations_When_Validate_Then_Valid()
  {
    UpdateLanguageTranslationsPayload empty = new();
    UpdateLanguageTranslationsPayload unique = new()
    {
      Translations =
      [
        new TranslationUpdate("Hello", "Bonjour"),
        new TranslationUpdate("hello", "bonjour"),
        new TranslationUpdate("RemoveMe", null)
      ]
    };

    Assert.True(_validator.Validate(empty).IsValid);
    Assert.True(_validator.Validate(unique).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail with TranslationsValidator when duplicate keys are present.")]
  public void Given_DuplicateKeys_When_Validate_Then_Invalid()
  {
    UpdateLanguageTranslationsPayload payload = new()
    {
      Translations =
      [
        new TranslationUpdate("Greeting", "Hello"),
        new TranslationUpdate("Greeting", "Hi")
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateLanguageTranslationsPayload.Translations) && e.ErrorCode == "TranslationsValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when any translation item has an invalid key.")]
  public void Given_InvalidTranslationItem_When_Validate_Then_Invalid()
  {
    UpdateLanguageTranslationsPayload payload = new()
    {
      Translations =
      [
        new TranslationUpdate("ValidKey", "Hello"),
        new TranslationUpdate("bad-key", "Oops")
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName.StartsWith(nameof(UpdateLanguageTranslationsPayload.Translations)));
  }
}
