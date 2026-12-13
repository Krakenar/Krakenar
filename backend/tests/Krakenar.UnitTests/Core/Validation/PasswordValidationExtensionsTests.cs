using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Settings;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordValidationExtensionsTests
{
  private sealed class TestModel
  {
    public string Password { get; init; } = string.Empty;
  }

  private sealed class TestValidator : AbstractValidator<TestModel>
  {
    public TestValidator(IPasswordSettings settings)
    {
      RuleFor(x => x.Password).Password(settings);
    }
  }

  [Fact(DisplayName = "Password: it should accept a password that meets default complexity rules.")]
  public void Given_StrongPassword_When_Validate_Then_Valid()
  {
    PasswordSettings settings = new();
    TestValidator validator = new(settings);

    ValidationResult result = validator.Validate(new TestModel { Password = "Abcd12!@" });

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Password: it should report PasswordRequiresDigit when no digit is present.")]
  public void Given_NoDigit_When_Validate_Then_PasswordRequiresDigit()
  {
    PasswordSettings settings = new();
    TestValidator validator = new(settings);

    ValidationResult result = validator.Validate(new TestModel { Password = "Abcdefg!" });

    Assert.Contains(result.Errors, e => e.ErrorCode == "PasswordRequiresDigit");
  }

  [Fact(DisplayName = "Password: it should report PasswordRequiresNonAlphanumeric when symbols are disabled in policy but required.")]
  public void Given_NoSymbol_When_Validate_Then_PasswordRequiresNonAlphanumeric()
  {
    PasswordSettings settings = new();
    TestValidator validator = new(settings);

    ValidationResult result = validator.Validate(new TestModel { Password = "Abcd1234" });

    Assert.Contains(result.Errors, e => e.ErrorCode == "PasswordRequiresNonAlphanumeric");
  }
}