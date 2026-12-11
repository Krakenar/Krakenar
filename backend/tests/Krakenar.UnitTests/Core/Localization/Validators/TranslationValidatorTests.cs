using FluentValidation.Results;
using Krakenar.Contracts.Localization;

namespace Krakenar.Core.Localization.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class TranslationValidatorTests
{
  private readonly TranslationValidator _validator = new();

  [Theory(DisplayName = "Validate: it should succeed for a valid key with any value (including null or empty).")]
  [InlineData("Hello", "World")]
  [InlineData("Hello", "")]
  [InlineData("Hello", null)]
  public void Given_ValidKey_When_Validate_Then_Valid(string key, string? value)
  {
    TranslationUpdate update = new(key, value);

    ValidationResult result = _validator.Validate(update);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when Key is empty or not a valid identifier.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("123invalid")]
  [InlineData("bad-key")]
  public void Given_InvalidKey_When_Validate_Then_Invalid(string key)
  {
    TranslationUpdate update = new(key, "value");

    ValidationResult result = _validator.Validate(update);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(TranslationUpdate.Key));
  }

  [Fact(DisplayName = "Validate: it should enforce Identifier.MaximumLength boundary on Key.")]
  public void Given_KeyAtAndOverMaxLength_When_Validate_Then_BoundaryEnforced()
  {
    TranslationUpdate atMax = new(new string('a', Identifier.MaximumLength), "value");
    TranslationUpdate overMax = new(new string('a', Identifier.MaximumLength + 1), "value");

    Assert.True(_validator.Validate(atMax).IsValid);

    ValidationResult overResult = _validator.Validate(overMax);
    Assert.False(overResult.IsValid);
    Assert.Contains(overResult.Errors, e => e.PropertyName == nameof(TranslationUpdate.Key) && e.ErrorCode == "MaximumLengthValidator");
  }
}
