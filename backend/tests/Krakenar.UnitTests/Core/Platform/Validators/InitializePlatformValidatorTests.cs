using FluentValidation.Results;
using Krakenar.Core.Platform.Commands;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Platform.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class InitializePlatformValidatorTests
{
  private readonly InitializePlatformValidator _validator = new(new UniqueNameSettings(), new PasswordSettings());

  [Fact(DisplayName = "Validate: it should succeed for a locale without credentials.")]
  public void Given_LocaleOnly_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new InitializePlatformCommand("en-US", null, null)).IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for a locale with a valid username and password.")]
  public void Given_LocaleAndCredentials_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new InitializePlatformCommand("fr", "admin", "Abcd12!@")).IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when DefaultLocale is empty or not a locale.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("not-a-locale")]
  public void Given_InvalidLocale_When_Validate_Then_Invalid(string locale)
  {
    ValidationResult result = _validator.Validate(new InitializePlatformCommand(locale, null, null));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(InitializePlatformCommand.DefaultLocale));
  }

  [Fact(DisplayName = "Validate: it should fail when Username is not a unique name.")]
  public void Given_InvalidUsername_When_Validate_Then_Invalid()
  {
    ValidationResult result = _validator.Validate(new InitializePlatformCommand("en", "admin!", "Abcd12!@"));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(InitializePlatformCommand.Username));
  }

  [Fact(DisplayName = "Validate: it should fail when Username is set and Password is empty.")]
  public void Given_UsernameWithoutPassword_When_Validate_Then_NotEmptyValidator()
  {
    ValidationResult result = _validator.Validate(new InitializePlatformCommand("en", "admin", "  "));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(InitializePlatformCommand.Password) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Password is set and Username is empty.")]
  public void Given_PasswordWithoutUsername_When_Validate_Then_NotEmptyValidator()
  {
    ValidationResult result = _validator.Validate(new InitializePlatformCommand("en", "  ", "Abcd12!@"));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(InitializePlatformCommand.Username) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Password does not meet password settings.")]
  public void Given_WeakPassword_When_Validate_Then_PasswordTooShort()
  {
    ValidationResult result = _validator.Validate(new InitializePlatformCommand("en", "admin", "Ab1!"));

    Assert.Contains(result.Errors, e => e.ErrorCode == "PasswordTooShort");
  }
}
