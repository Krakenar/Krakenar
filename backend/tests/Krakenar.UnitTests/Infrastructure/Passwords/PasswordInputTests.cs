using FluentValidation;
using Krakenar.Core.Settings;

namespace Krakenar.Infrastructure.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordInputTests
{
  [Fact(DisplayName = "ctor: it should accept a password that satisfies the settings.")]
  public void Given_ValidPassword_When_Constructed_Then_PasswordExposed()
  {
    PasswordSettings settings = new(6, 3, false, false, false, false, "PBKDF2");

    PasswordInput input = new(settings, "abcdef");

    Assert.Equal("abcdef", input.Password);
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when the password is too short.")]
  public void Given_ShortPassword_When_Constructed_Then_ValidationException()
  {
    PasswordSettings settings = new();

    ValidationException exception = Assert.Throws<ValidationException>(() => new PasswordInput(settings, "Ab1!"));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "PasswordTooShort");
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when unique character requirement is not met.")]
  public void Given_InsufficientUniqueChars_When_Constructed_Then_ValidationException()
  {
    PasswordSettings settings = new(requiredLength: 8, requiredUniqueChars: 8, requireNonAlphanumeric: false, requireLowercase: false, requireUppercase: false, requireDigit: false, hashingStrategy: "PBKDF2");

    ValidationException exception = Assert.Throws<ValidationException>(() => new PasswordInput(settings, "aaaaaaaa"));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "PasswordRequiresUniqueChars");
  }

  [Fact(DisplayName = "ctor: it should throw ValidationException when the password is empty.")]
  public void Given_EmptyPassword_When_Constructed_Then_NotEmptyValidator()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new PasswordInput(new PasswordSettings(), string.Empty));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator");
  }
}