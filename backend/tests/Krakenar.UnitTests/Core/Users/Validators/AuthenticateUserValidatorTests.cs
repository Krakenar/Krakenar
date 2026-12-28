using FluentValidation.Results;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;

namespace Krakenar.Core.Users.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class AuthenticateUserValidatorTests
{
  private readonly AuthenticateUserValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for credentials at the maximum lengths.")]
  public void Given_MaximumLengths_When_Validate_Then_Valid()
  {
    AuthenticateUserPayload payload = new(new string('a', UniqueName.MaximumLength), new string('b', Password.MaximumLength));

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when Username is empty.")]
  public void Given_EmptyUsername_When_Validate_Then_NotEmptyValidator()
  {
    ValidationResult result = _validator.Validate(new AuthenticateUserPayload(string.Empty, "P@s$W0rD"));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(AuthenticateUserPayload.Username) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Password is empty.")]
  public void Given_EmptyPassword_When_Validate_Then_NotEmptyValidator()
  {
    ValidationResult result = _validator.Validate(new AuthenticateUserPayload("admin", string.Empty));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(AuthenticateUserPayload.Password) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Username exceeds UniqueName.MaximumLength.")]
  public void Given_UsernameTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    ValidationResult result = _validator.Validate(new AuthenticateUserPayload(new string('a', UniqueName.MaximumLength + 1), "P@s$W0rD"));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(AuthenticateUserPayload.Username) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Password exceeds Password.MaximumLength.")]
  public void Given_PasswordTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    ValidationResult result = _validator.Validate(new AuthenticateUserPayload("admin", new string('b', Password.MaximumLength + 1)));

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(AuthenticateUserPayload.Password) && e.ErrorCode == "MaximumLengthValidator");
  }
}
