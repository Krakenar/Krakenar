using FluentValidation.Results;
using Krakenar.Client.Validators;
using Krakenar.Contracts;

namespace Krakenar.Client.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CredentialsValidatorTests
{
  private readonly CredentialsValidator _validator = new();

  [Fact(DisplayName = "It should accept credentials with a username and password.")]
  public void Given_UsernameAndPassword_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new Credentials("ada", "secret")).IsValid);
  }

  [Theory(DisplayName = "It should reject an empty or white-space username.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankUsername_When_Validate_Then_NotEmptyValidator(string username)
  {
    ValidationResult result = _validator.Validate(new Credentials(username, "secret"));

    ValidationFailure failure = Assert.Single(result.Errors);
    Assert.Equal("Username", failure.PropertyName);
    Assert.Equal("NotEmptyValidator", failure.ErrorCode);
  }

  [Theory(DisplayName = "It should reject an empty or white-space password.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankPassword_When_Validate_Then_NotEmptyValidator(string password)
  {
    ValidationResult result = _validator.Validate(new Credentials("ada", password));

    ValidationFailure failure = Assert.Single(result.Errors);
    Assert.Equal("Password", failure.PropertyName);
    Assert.Equal("NotEmptyValidator", failure.ErrorCode);
  }

  [Fact(DisplayName = "It should reject credentials when both username and password are missing.")]
  public void Given_BlankCredentials_When_Validate_Then_BothErrors()
  {
    ValidationResult result = _validator.Validate(new Credentials("", ""));

    Assert.Equal(2, result.Errors.Count);
    Assert.Contains(result.Errors, error => error.PropertyName == "Username" && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == "Password" && error.ErrorCode == "NotEmptyValidator");
  }
}
