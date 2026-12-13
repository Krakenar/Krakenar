using FluentValidation;

namespace Krakenar.Core.Settings;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordSettingsTests
{
  [Fact(DisplayName = "ctor: it should accept coherent settings.")]
  public void Given_ValidSettings_When_Constructed_Then_PropertiesSet()
  {
    PasswordSettings settings = new(10, 4, false, true, true, true, "PBKDF2");

    Assert.Equal(10, settings.RequiredLength);
    Assert.Equal(4, settings.RequiredUniqueChars);
    Assert.False(settings.RequireNonAlphanumeric);
    Assert.Equal("PBKDF2", settings.HashingStrategy);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when RequiredUniqueChars exceeds RequiredLength.")]
  public void Given_UniqueCharsAboveLength_When_Constructed_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => new PasswordSettings(4, 5, false, false, false, false, "PBKDF2"));
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when RequiredLength is below the minimum implied by complexity flags.")]
  public void Given_LengthBelowComplexityMinimum_When_Constructed_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => new PasswordSettings(2, 2, true, true, true, true, "PBKDF2"));
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when HashingStrategy is empty.")]
  public void Given_EmptyHashingStrategy_When_Constructed_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => new PasswordSettings(8, 8, true, true, true, true, string.Empty));
  }

  [Fact(DisplayName = "ctor: it should copy settings from IPasswordSettings.")]
  public void Given_PasswordSettings_When_CopyConstructed_Then_EqualValues()
  {
    PasswordSettings source = new(12, 6, false, false, true, false, "PBKDF2");

    PasswordSettings copy = new(source);

    Assert.Equal(source.RequiredLength, copy.RequiredLength);
    Assert.Equal(source.RequiredUniqueChars, copy.RequiredUniqueChars);
    Assert.Equal(source.HashingStrategy, copy.HashingStrategy);
  }
}