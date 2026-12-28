using Bogus;
using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;

namespace Krakenar.Core.Sessions.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SignInSessionValidatorTests
{
  private readonly Faker _faker = new();
  private readonly SignInSessionValidator _validator = new();

  [Fact(DisplayName = "It should accept a username and a password.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    SignInSessionPayload payload = new(_faker.Internet.UserName(), _faker.Internet.Password());

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty username.")]
  public void Given_EmptyUsername_When_Validate_Then_NotEmptyValidator()
  {
    SignInSessionPayload payload = new(string.Empty, _faker.Internet.Password());

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => _validator.ValidateAndThrow(payload));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "Username");
  }

  [Fact(DisplayName = "It should reject an empty password.")]
  public void Given_EmptyPassword_When_Validate_Then_NotEmptyValidator()
  {
    SignInSessionPayload payload = new(_faker.Internet.UserName(), string.Empty);

    Assert.Contains(_validator.Validate(payload).Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "Password");
  }

  [Fact(DisplayName = "It should reject whitespace username and password.")]
  public void Given_WhitespaceCredentials_When_Validate_Then_NotEmptyValidator()
  {
    var result = _validator.Validate(new SignInSessionPayload("   ", "   "));

    Assert.Contains(result.Errors, error => error.PropertyName == "Username" && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == "Password" && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should accept a username and a password at the maximum lengths.")]
  public void Given_MaximumLengths_When_Validate_Then_Valid()
  {
    SignInSessionPayload payload = new(new string('a', UniqueName.MaximumLength), new string('b', Password.MaximumLength));

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject a username longer than UniqueName.MaximumLength.")]
  public void Given_UsernameTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    SignInSessionPayload payload = new(new string('a', UniqueName.MaximumLength + 1), _faker.Internet.Password());

    Assert.Contains(_validator.Validate(payload).Errors, error => error.PropertyName == "Username" && error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "It should reject a password longer than Password.MaximumLength.")]
  public void Given_PasswordTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    SignInSessionPayload payload = new(_faker.Internet.UserName(), new string('b', Password.MaximumLength + 1));

    Assert.Contains(_validator.Validate(payload).Errors, error => error.PropertyName == "Password" && error.ErrorCode == "MaximumLengthValidator");
  }
}
