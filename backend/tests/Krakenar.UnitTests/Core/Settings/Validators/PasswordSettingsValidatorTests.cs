using FluentValidation.Results;
using Krakenar.Contracts.Settings;

namespace Krakenar.Core.Settings.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordSettingsValidatorTests
{
  private readonly PasswordSettingsValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for the default password settings.")]
  public void Given_DefaultSettings_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new PasswordSettingsDto()).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when RequiredUniqueChars exceeds RequiredLength.")]
  public void Given_UniqueCharsAboveLength_When_Validate_Then_Invalid()
  {
    PasswordSettingsDto settings = new(4, 5, false, false, false, false, "PBKDF2");

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IPasswordSettings.RequiredUniqueChars) && e.ErrorCode == "LessThanOrEqualValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when RequiredLength is below the minimum implied by complexity flags.")]
  public void Given_LengthBelowComplexityMinimum_When_Validate_Then_Invalid()
  {
    PasswordSettingsDto settings = new(2, 2, true, true, true, true, "PBKDF2");

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IPasswordSettings.RequiredLength) && e.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when HashingStrategy is empty.")]
  public void Given_EmptyHashingStrategy_When_Validate_Then_Invalid()
  {
    PasswordSettingsDto settings = new(8, 8, true, true, true, true, string.Empty);

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IPasswordSettings.HashingStrategy) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when RequiredUniqueChars equals RequiredLength.")]
  public void Given_UniqueCharsEqualToLength_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new PasswordSettingsDto(4, 4, true, true, true, true, "PBKDF2")).IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for the minimum password length when complexity flags are disabled.")]
  public void Given_MinimumPasswordLength_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new PasswordSettingsDto(1, 1, false, false, false, false, "PBKDF2")).IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for the maximum hashing strategy length.")]
  public void Given_MaximumHashingStrategy_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new PasswordSettingsDto(8, 8, true, true, true, true, new string('P', byte.MaxValue))).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when HashingStrategy exceeds the maximum length.")]
  public void Given_HashingStrategyTooLong_When_Validate_Then_Invalid()
  {
    PasswordSettingsDto settings = new(8, 8, true, true, true, true, new string('P', byte.MaxValue + 1));

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IPasswordSettings.HashingStrategy) && e.ErrorCode == "MaximumLengthValidator");
  }
}
