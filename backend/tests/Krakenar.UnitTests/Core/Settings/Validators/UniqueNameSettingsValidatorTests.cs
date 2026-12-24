using FluentValidation.Results;
using Krakenar.Contracts.Settings;

namespace Krakenar.Core.Settings.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UniqueNameSettingsValidatorTests
{
  private readonly UniqueNameSettingsValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for the default unique name settings.")]
  public void Given_DefaultSettings_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new UniqueNameSettingsDto()).IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed when AllowedCharacters is null.")]
  public void Given_NullAllowedCharacters_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new UniqueNameSettingsDto(allowedCharacters: null)).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when AllowedCharacters is empty.")]
  public void Given_EmptyAllowedCharacters_When_Validate_Then_Invalid()
  {
    ValidationResult result = _validator.Validate(new UniqueNameSettingsDto(string.Empty));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IUniqueNameSettings.AllowedCharacters) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed for a single allowed character.")]
  public void Given_SingleAllowedCharacter_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new UniqueNameSettingsDto("a")).IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for the maximum allowed-character length.")]
  public void Given_MaximumAllowedCharacters_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new UniqueNameSettingsDto(new string('a', byte.MaxValue))).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when AllowedCharacters exceeds the maximum length.")]
  public void Given_AllowedCharactersTooLong_When_Validate_Then_Invalid()
  {
    ValidationResult result = _validator.Validate(new UniqueNameSettingsDto(new string('a', byte.MaxValue + 1)));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IUniqueNameSettings.AllowedCharacters) && e.ErrorCode == "MaximumLengthValidator");
  }
}
