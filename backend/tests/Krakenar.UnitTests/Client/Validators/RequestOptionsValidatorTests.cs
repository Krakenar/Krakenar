using FluentValidation.Results;
using Krakenar.Client.Validators;
using Krakenar.Contracts;

namespace Krakenar.Client.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class RequestOptionsValidatorTests
{
  private readonly RequestOptionsValidator _validator = new();

  [Fact(DisplayName = "It should accept options with no authentication method.")]
  public void Given_NoAuthentication_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new RequestOptions { Realm = "acme", Subject = "admin" }).IsValid);
  }

  [Theory(DisplayName = "It should accept a single authentication method.")]
  [InlineData("apiKey")]
  [InlineData("basic")]
  [InlineData("bearer")]
  public void Given_SingleAuthenticationMethod_When_Validate_Then_Valid(string method)
  {
    RequestOptions options = method switch
    {
      "apiKey" => new RequestOptions { ApiKey = "key" },
      "basic" => new RequestOptions { Basic = new Credentials("ada", "secret") },
      _ => new RequestOptions { Bearer = "token" }
    };

    Assert.True(_validator.Validate(options).IsValid);
  }

  [Theory(DisplayName = "It should reject more than one authentication method.")]
  [InlineData("key", null, "token")]
  [InlineData("key", "basic", null)]
  [InlineData(null, "basic", "token")]
  [InlineData("key", "basic", "token")]
  public void Given_MultipleAuthenticationMethods_When_Validate_Then_AuthenticationMethodValidator(string? apiKey, string? basic, string? bearer)
  {
    RequestOptions options = new()
    {
      ApiKey = apiKey,
      Basic = basic is null ? null : new Credentials("ada", "secret"),
      Bearer = bearer
    };

    ValidationResult result = _validator.Validate(options);

    ValidationFailure failure = Assert.Single(result.Errors);
    Assert.Equal("AuthenticationMethodValidator", failure.ErrorCode);
    Assert.Equal("Only one authentication method may be specified.", failure.ErrorMessage);
  }

  [Fact(DisplayName = "It should reject basic credentials with a blank username or password.")]
  public void Given_BlankBasicCredentials_When_Validate_Then_CredentialsErrors()
  {
    ValidationResult result = _validator.Validate(new RequestOptions { Basic = new Credentials(" ", "") });

    Assert.Contains(result.Errors, error => error.PropertyName == "Basic.Username" && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == "Basic.Password" && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should treat an empty API key as a specified authentication method.")]
  public void Given_EmptyApiKeyAndBearer_When_Validate_Then_AuthenticationMethodValidator()
  {
    ValidationResult result = _validator.Validate(new RequestOptions { ApiKey = "", Bearer = "token" });

    ValidationFailure failure = Assert.Single(result.Errors);
    Assert.Equal("AuthenticationMethodValidator", failure.ErrorCode);
  }
}
