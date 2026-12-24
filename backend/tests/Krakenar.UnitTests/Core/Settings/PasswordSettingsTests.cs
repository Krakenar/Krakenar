using FluentValidation;
using Krakenar.Contracts.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Settings;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordSettingsTests
{
  [Fact(DisplayName = "ctor: it should use the default password settings.")]
  public void Given_DefaultConstructor_When_Constructed_Then_DefaultsSet()
  {
    PasswordSettings settings = new();

    Assert.Equal(8, settings.RequiredLength);
    Assert.Equal(8, settings.RequiredUniqueChars);
    Assert.True(settings.RequireNonAlphanumeric);
    Assert.True(settings.RequireLowercase);
    Assert.True(settings.RequireUppercase);
    Assert.True(settings.RequireDigit);
    Assert.Equal("PBKDF2", settings.HashingStrategy);
  }

  [Fact(DisplayName = "ctor: it should accept coherent settings.")]
  public void Given_ValidSettings_When_Constructed_Then_PropertiesSet()
  {
    PasswordSettings settings = new(10, 4, false, true, true, true, "PBKDF2");

    Assert.Equal(10, settings.RequiredLength);
    Assert.Equal(4, settings.RequiredUniqueChars);
    Assert.False(settings.RequireNonAlphanumeric);
    Assert.True(settings.RequireLowercase);
    Assert.True(settings.RequireUppercase);
    Assert.True(settings.RequireDigit);
    Assert.Equal("PBKDF2", settings.HashingStrategy);
  }

  [Fact(DisplayName = "Create: it should copy settings from IPasswordSettings.")]
  public void Given_PasswordSettings_When_Create_Then_EqualValues()
  {
    PasswordSettingsDto source = new(12, 6, false, false, true, false, "ARGON2ID");

    PasswordSettings copy = PasswordSettings.Create(source);

    Assert.Equal(source.RequiredLength, copy.RequiredLength);
    Assert.Equal(source.RequiredUniqueChars, copy.RequiredUniqueChars);
    Assert.Equal(source.RequireNonAlphanumeric, copy.RequireNonAlphanumeric);
    Assert.Equal(source.RequireLowercase, copy.RequireLowercase);
    Assert.Equal(source.RequireUppercase, copy.RequireUppercase);
    Assert.Equal(source.RequireDigit, copy.RequireDigit);
    Assert.Equal(source.HashingStrategy, copy.HashingStrategy);
  }

  [Fact(DisplayName = "Create: it should preserve a non-default hashing strategy.")]
  public void Given_Argon2idHashingStrategy_When_Create_Then_HashingStrategySet()
  {
    PasswordSettingsDto source = new(8, 8, true, true, true, true, "Argon2id");

    PasswordSettings settings = PasswordSettings.Create(source);

    Assert.Equal("Argon2id", settings.HashingStrategy);
  }

  [Fact(DisplayName = "Create: it should throw ValidationException when RequiredUniqueChars exceeds RequiredLength.")]
  public void Given_UniqueCharsAboveLength_When_Create_Then_ValidationException()
  {
    PasswordSettingsDto source = new(4, 5, false, false, false, false, "PBKDF2");

    ValidationException exception = Assert.Throws<ValidationException>(() => PasswordSettings.Create(source));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.RequiredUniqueChars) && e.ErrorCode == "LessThanOrEqualValidator");
  }

  [Fact(DisplayName = "Create: it should throw ValidationException when HashingStrategy is empty.")]
  public void Given_EmptyHashingStrategy_When_Create_Then_ValidationException()
  {
    PasswordSettingsDto source = new(8, 8, true, true, true, true, string.Empty);

    ValidationException exception = Assert.Throws<ValidationException>(() => PasswordSettings.Create(source));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.HashingStrategy) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Create: it should accept RequiredUniqueChars equal to RequiredLength.")]
  public void Given_UniqueCharsEqualToLength_When_Create_Then_PropertiesSet()
  {
    PasswordSettingsDto source = new(4, 4, true, true, true, true, "PBKDF2");

    PasswordSettings settings = PasswordSettings.Create(source);

    Assert.Equal(4, settings.RequiredLength);
    Assert.Equal(4, settings.RequiredUniqueChars);
  }

  [Fact(DisplayName = "Create: it should accept the maximum hashing strategy length.")]
  public void Given_MaximumHashingStrategy_When_Create_Then_ValueSet()
  {
    string hashingStrategy = new('P', byte.MaxValue);
    PasswordSettingsDto source = new(8, 8, true, true, true, true, hashingStrategy);

    PasswordSettings settings = PasswordSettings.Create(source);

    Assert.Equal(hashingStrategy, settings.HashingStrategy);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when RequiredUniqueChars exceeds RequiredLength.")]
  public void Given_UniqueCharsAboveLength_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new PasswordSettings(4, 5, false, false, false, false, "PBKDF2"));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.RequiredUniqueChars) && e.ErrorCode == "LessThanOrEqualValidator");
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when RequiredLength is below the minimum implied by complexity flags.")]
  public void Given_LengthBelowComplexityMinimum_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new PasswordSettings(2, 2, true, true, true, true, "PBKDF2"));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.RequiredLength) && e.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when HashingStrategy is empty.")]
  public void Given_EmptyHashingStrategy_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new PasswordSettings(8, 8, true, true, true, true, string.Empty));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.HashingStrategy) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when HashingStrategy is white space.")]
  public void Given_WhiteSpaceHashingStrategy_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new PasswordSettings(8, 8, true, true, true, true, "   "));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.HashingStrategy) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "ctor: it should accept RequiredUniqueChars equal to RequiredLength.")]
  public void Given_UniqueCharsEqualToLength_When_Constructed_Then_PropertiesSet()
  {
    PasswordSettings settings = new(4, 4, true, true, true, true, "PBKDF2");

    Assert.Equal(4, settings.RequiredLength);
    Assert.Equal(4, settings.RequiredUniqueChars);
  }

  [Fact(DisplayName = "ctor: it should accept the minimum password length when complexity flags are disabled.")]
  public void Given_MinimumPasswordLength_When_Constructed_Then_PropertiesSet()
  {
    PasswordSettings settings = new(1, 1, false, false, false, false, "PBKDF2");

    Assert.Equal(1, settings.RequiredLength);
    Assert.Equal(1, settings.RequiredUniqueChars);
  }

  [Fact(DisplayName = "ctor: it should accept the maximum hashing strategy length.")]
  public void Given_MaximumHashingStrategy_When_Constructed_Then_ValueSet()
  {
    string hashingStrategy = new('P', byte.MaxValue);

    PasswordSettings settings = new(8, 8, true, true, true, true, hashingStrategy);

    Assert.Equal(hashingStrategy, settings.HashingStrategy);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when HashingStrategy exceeds the maximum length.")]
  public void Given_HashingStrategyTooLong_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(
      () => new PasswordSettings(8, 8, true, true, true, true, new string('P', byte.MaxValue + 1)));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.HashingStrategy) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Initialize: it should succeed for the default settings.")]
  public void Given_Defaults_When_Initialize_Then_Valid()
  {
    PasswordSettings settings = PasswordSettings.Initialize();

    Assert.Equal(8, settings.RequiredLength);
    Assert.Equal(8, settings.RequiredUniqueChars);
    Assert.True(settings.RequireNonAlphanumeric);
    Assert.True(settings.RequireLowercase);
    Assert.True(settings.RequireUppercase);
    Assert.True(settings.RequireDigit);
    Assert.Equal("PBKDF2", settings.HashingStrategy);
  }

  [Fact(DisplayName = "Initialize: it should keep the default settings when configuration has no Passwords section.")]
  public void Given_EmptyConfiguration_When_Initialize_Then_DefaultsReturned()
  {
    IConfiguration configuration = CreateConfiguration([]);

    PasswordSettings settings = PasswordSettings.Initialize(configuration);

    Assert.Equal(8, settings.RequiredLength);
    Assert.Equal("PBKDF2", settings.HashingStrategy);
  }

  [Fact(DisplayName = "Initialize: it should bind settings from the Passwords section.")]
  public void Given_Configuration_When_Initialize_Then_SectionBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Passwords:RequiredLength", "10"),
      ("Passwords:RequiredUniqueChars", "5"),
      ("Passwords:RequireNonAlphanumeric", "false"),
      ("Passwords:RequireLowercase", "true"),
      ("Passwords:RequireUppercase", "true"),
      ("Passwords:RequireDigit", "false"),
      ("Passwords:HashingStrategy", "ARGON2ID"));

    PasswordSettings settings = PasswordSettings.Initialize(configuration);

    Assert.Equal(10, settings.RequiredLength);
    Assert.Equal(5, settings.RequiredUniqueChars);
    Assert.False(settings.RequireNonAlphanumeric);
    Assert.True(settings.RequireLowercase);
    Assert.True(settings.RequireUppercase);
    Assert.False(settings.RequireDigit);
    Assert.Equal("ARGON2ID", settings.HashingStrategy);
  }

  [Fact(DisplayName = "Initialize: it should keep default values when the section omits them.")]
  public void Given_PartialSection_When_Initialize_Then_MissingValuesDefaulted()
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:RequiredLength", "12"));

    PasswordSettings settings = PasswordSettings.Initialize(configuration);

    Assert.Equal(12, settings.RequiredLength);
    Assert.Equal(8, settings.RequiredUniqueChars);
    Assert.True(settings.RequireDigit);
    Assert.Equal("PBKDF2", settings.HashingStrategy);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when RequiredUniqueChars exceeds RequiredLength.")]
  public void Given_UniqueCharsAboveLength_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Passwords:RequiredLength", "4"),
      ("Passwords:RequiredUniqueChars", "5"),
      ("Passwords:RequireNonAlphanumeric", "false"),
      ("Passwords:RequireLowercase", "false"),
      ("Passwords:RequireUppercase", "false"),
      ("Passwords:RequireDigit", "false"));

    ValidationException exception = Assert.Throws<ValidationException>(() => PasswordSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.RequiredUniqueChars) && e.ErrorCode == "LessThanOrEqualValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when HashingStrategy is empty.")]
  public void Given_EmptyHashingStrategy_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:HashingStrategy", string.Empty));

    ValidationException exception = Assert.Throws<ValidationException>(() => PasswordSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(PasswordSettings.HashingStrategy) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Initialize: it should accept the minimum password length when complexity flags are disabled.")]
  public void Given_MinimumPasswordLength_When_Initialize_Then_Valid()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Passwords:RequiredLength", "1"),
      ("Passwords:RequiredUniqueChars", "1"),
      ("Passwords:RequireNonAlphanumeric", "false"),
      ("Passwords:RequireLowercase", "false"),
      ("Passwords:RequireUppercase", "false"),
      ("Passwords:RequireDigit", "false"),
      ("Passwords:HashingStrategy", "PBKDF2"));

    PasswordSettings settings = PasswordSettings.Initialize(configuration);

    Assert.Equal(1, settings.RequiredLength);
    Assert.Equal(1, settings.RequiredUniqueChars);
    Assert.False(settings.RequireNonAlphanumeric);
    Assert.False(settings.RequireDigit);
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}
