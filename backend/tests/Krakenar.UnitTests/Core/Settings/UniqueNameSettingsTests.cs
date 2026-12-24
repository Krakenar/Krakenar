using Bogus;
using Krakenar.Contracts.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Settings;

[Trait(Traits.Category, Categories.Unit)]
public class UniqueNameSettingsTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "ctor: it should use the default allowed characters.")]
  public void Given_DefaultConstructor_When_Constructed_Then_DefaultAllowedCharacters()
  {
    UniqueNameSettings settings = new();

    Assert.Equal("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+", settings.AllowedCharacters);
  }

  [Fact(DisplayName = "ctor: it should accept a custom allowed-character set.")]
  public void Given_AllowedCharacters_When_Constructed_Then_ValueSet()
  {
    string allowedCharacters = _faker.Random.String2(12, "abcXYZ012-_");

    UniqueNameSettings settings = new(allowedCharacters);

    Assert.Equal(allowedCharacters, settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Create: it should copy settings from IUniqueNameSettings.")]
  public void Given_UniqueNameSettings_When_Create_Then_EqualValues()
  {
    UniqueNameSettingsDto source = new("abcXYZ");

    UniqueNameSettings copy = UniqueNameSettings.Create(source);

    Assert.Equal(source.AllowedCharacters, copy.AllowedCharacters);
  }

  [Fact(DisplayName = "Create: it should accept a null allowed-character set.")]
  public void Given_NullAllowedCharacters_When_Create_Then_NullReturned()
  {
    UniqueNameSettingsDto source = new(allowedCharacters: null);

    UniqueNameSettings settings = UniqueNameSettings.Create(source);

    Assert.Null(settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Create: it should throw ValidationException when AllowedCharacters is empty.")]
  public void Given_EmptyAllowedCharacters_When_Create_Then_ValidationException()
  {
    UniqueNameSettingsDto source = new(string.Empty);

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => UniqueNameSettings.Create(source));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UniqueNameSettings.AllowedCharacters) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Create: it should accept a single allowed character.")]
  public void Given_SingleAllowedCharacter_When_Create_Then_ValueSet()
  {
    UniqueNameSettingsDto source = new("a");

    UniqueNameSettings settings = UniqueNameSettings.Create(source);

    Assert.Equal("a", settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Create: it should throw ValidationException when AllowedCharacters exceeds the maximum length.")]
  public void Given_AllowedCharactersTooLong_When_Create_Then_ValidationException()
  {
    UniqueNameSettingsDto source = new(new string('a', byte.MaxValue + 1));

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => UniqueNameSettings.Create(source));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UniqueNameSettings.AllowedCharacters) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "ctor: it should accept a null allowed-character set.")]
  public void Given_NullAllowedCharacters_When_Constructed_Then_NullReturned()
  {
    UniqueNameSettings settings = new(allowedCharacters: null);

    Assert.Null(settings.AllowedCharacters);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when AllowedCharacters is empty.")]
  public void Given_EmptyAllowedCharacters_When_Constructed_Then_ValidationException()
  {
    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => new UniqueNameSettings(string.Empty));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UniqueNameSettings.AllowedCharacters) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "ctor: it should accept a single allowed character.")]
  public void Given_SingleAllowedCharacter_When_Constructed_Then_ValueSet()
  {
    UniqueNameSettings settings = new("a");

    Assert.Equal("a", settings.AllowedCharacters);
  }

  [Fact(DisplayName = "ctor: it should accept the maximum allowed-character length.")]
  public void Given_MaximumAllowedCharacters_When_Constructed_Then_ValueSet()
  {
    string allowedCharacters = new('a', byte.MaxValue);

    UniqueNameSettings settings = new(allowedCharacters);

    Assert.Equal(allowedCharacters, settings.AllowedCharacters);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when AllowedCharacters exceeds the maximum length.")]
  public void Given_AllowedCharactersTooLong_When_Constructed_Then_ValidationException()
  {
    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => new UniqueNameSettings(new string('a', byte.MaxValue + 1)));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UniqueNameSettings.AllowedCharacters) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Initialize: it should succeed for the default settings.")]
  public void Given_Defaults_When_Initialize_Then_Valid()
  {
    UniqueNameSettings settings = UniqueNameSettings.Initialize();

    Assert.Equal("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+", settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Initialize: it should keep the default settings when configuration has no UniqueNames section.")]
  public void Given_EmptyConfiguration_When_Initialize_Then_DefaultsReturned()
  {
    IConfiguration configuration = CreateConfiguration([]);

    UniqueNameSettings settings = UniqueNameSettings.Initialize(configuration);

    Assert.Equal("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+", settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Initialize: it should bind settings from the UniqueNames section.")]
  public void Given_Configuration_When_Initialize_Then_SectionBound()
  {
    IConfiguration configuration = CreateConfiguration(("UniqueNames:AllowedCharacters", "abcXYZ012-_"));

    UniqueNameSettings settings = UniqueNameSettings.Initialize(configuration);

    Assert.Equal("abcXYZ012-_", settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Initialize: it should keep the default allowed characters when the section omits them.")]
  public void Given_EmptySection_When_Initialize_Then_DefaultAllowedCharacters()
  {
    IConfiguration configuration = CreateConfiguration(("UniqueNames:Other", "ignored"));

    UniqueNameSettings settings = UniqueNameSettings.Initialize(configuration);

    Assert.Equal("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+", settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when AllowedCharacters is empty.")]
  public void Given_EmptyAllowedCharacters_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("UniqueNames:AllowedCharacters", string.Empty));

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => UniqueNameSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UniqueNameSettings.AllowedCharacters) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Initialize: it should accept the maximum allowed-character length.")]
  public void Given_MaximumAllowedCharacters_When_Initialize_Then_Valid()
  {
    string allowedCharacters = new('a', byte.MaxValue);
    IConfiguration configuration = CreateConfiguration(("UniqueNames:AllowedCharacters", allowedCharacters));

    UniqueNameSettings settings = UniqueNameSettings.Initialize(configuration);

    Assert.Equal(allowedCharacters, settings.AllowedCharacters);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when AllowedCharacters exceeds the maximum length.")]
  public void Given_AllowedCharactersTooLong_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("UniqueNames:AllowedCharacters", new string('a', byte.MaxValue + 1)));

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => UniqueNameSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UniqueNameSettings.AllowedCharacters) && e.ErrorCode == "MaximumLengthValidator");
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}
