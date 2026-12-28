using FluentValidation.Results;
using Krakenar.Contracts.Tokens;

namespace Krakenar.Core.Tokens.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class ValidateTokenValidatorTests
{
  private readonly ValidateTokenValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed when Token is non-empty and Secret is within bounds or absent.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    ValidateTokenPayload noSecret = new("eyJhbGciOiJIUzI1NiJ9.e30.signature");
    ValidateTokenPayload minSecret = new("eyJhbGciOiJIUzI1NiJ9.e30.signature") { Secret = new string('a', SigningKey.MinimumLength) };
    ValidateTokenPayload maxSecret = new("eyJhbGciOiJIUzI1NiJ9.e30.signature") { Secret = new string('b', SigningKey.MaximumLength) };
    ValidateTokenPayload whitespaceSecret = new("eyJhbGciOiJIUzI1NiJ9.e30.signature") { Secret = "   " };

    Assert.True(_validator.Validate(noSecret).IsValid);
    Assert.True(_validator.Validate(minSecret).IsValid);
    Assert.True(_validator.Validate(maxSecret).IsValid);
    Assert.True(_validator.Validate(whitespaceSecret).IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when Token is empty or whitespace.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyToken_When_Validate_Then_Invalid(string token)
  {
    ValidateTokenPayload payload = new(token);

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ValidateTokenPayload.Token) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Secret is outside [MinimumLength, MaximumLength].")]
  public void Given_SecretOutsideBounds_When_Validate_Then_Invalid()
  {
    ValidateTokenPayload tooShort = new("jwt-token") { Secret = new string('a', SigningKey.MinimumLength - 1) };
    ValidateTokenPayload tooLong = new("jwt-token") { Secret = new string('a', SigningKey.MaximumLength + 1) };

    ValidationResult shortResult = _validator.Validate(tooShort);
    ValidationResult longResult = _validator.Validate(tooLong);

    Assert.False(shortResult.IsValid);
    Assert.Contains(shortResult.Errors, e => e.PropertyName == nameof(ValidateTokenPayload.Secret) && e.ErrorCode == "LengthValidator");
    Assert.False(longResult.IsValid);
    Assert.Contains(longResult.Errors, e => e.PropertyName == nameof(ValidateTokenPayload.Secret) && e.ErrorCode == "LengthValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when Token is at the maximum length.")]
  public void Given_MaximumTokenLength_When_Validate_Then_Valid()
  {
    ValidateTokenPayload payload = new(new string('a', 8 * 1024));

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when Token exceeds the maximum length.")]
  public void Given_TokenTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    ValidateTokenPayload payload = new(new string('a', 8 * 1024 + 1));

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ValidateTokenPayload.Token) && e.ErrorCode == "MaximumLengthValidator");
  }
}
