using FluentValidation.Results;
using Krakenar.Contracts.Localization;

namespace Krakenar.Core.Localization.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateLanguageTranslationsValidatorTests
{
  private readonly UpdateLanguageTranslationsValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for empty or valid translations.")]
  public void Given_ValidTranslations_When_Validate_Then_Valid()
  {
    UpdateLanguageTranslationsPayload empty = new();
    UpdateLanguageTranslationsPayload unique = new()
    {
      Translations =
      {
        ["Hello"] = "Bonjour",
        ["hello"] = "bonjour",
        ["RemoveMe"] = null
      }
    };

    Assert.True(_validator.Validate(empty).IsValid);
    Assert.True(_validator.Validate(unique).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when any translation item has an invalid key.")]
  public void Given_InvalidTranslationItem_When_Validate_Then_Invalid()
  {
    UpdateLanguageTranslationsPayload payload = new()
    {
      Translations =
      {
        ["ValidKey"] = "Hello",
        ["bad-key"] = "Oops"
      }
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName.Contains("Key") && e.ErrorCode == "IdentifierValidator");
  }
}
