using FluentValidation.Results;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Tokens;

namespace Krakenar.Core.Tokens.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateTokenValidatorTests
{
  private readonly CreateTokenValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a minimal valid payload.")]
  public void Given_MinimalPayload_When_Validate_Then_Valid()
  {
    CreateTokenPayload payload = new();

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for a full valid payload with Secret at MinimumLength and MaximumLength boundaries.")]
  public void Given_FullValidPayload_When_Validate_Then_Valid()
  {
    CreateTokenPayload minSecretPayload = new()
    {
      IsConsumable = true,
      Algorithm = "HS256",
      Audience = "https://api.example.com",
      Issuer = "https://auth.example.com",
      LifetimeSeconds = 1,
      Secret = new string('a', SigningKey.MinimumLength),
      Type = "JWT",
      Subject = "user-123",
      Email = new EmailPayload("user@example.com", isVerified: true),
      Claims = [new ClaimDto("role", "admin")]
    };
    CreateTokenPayload maxSecretPayload = new()
    {
      Secret = new string('b', SigningKey.MaximumLength)
    };

    Assert.True(_validator.Validate(minSecretPayload).IsValid);
    Assert.True(_validator.Validate(maxSecretPayload).IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when LifetimeSeconds is zero or negative.")]
  [InlineData(0)]
  [InlineData(-1)]
  [InlineData(-3600)]
  public void Given_NonPositiveLifetimeSeconds_When_Validate_Then_Invalid(int lifetimeSeconds)
  {
    CreateTokenPayload payload = new() { LifetimeSeconds = lifetimeSeconds };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName.StartsWith(nameof(CreateTokenPayload.LifetimeSeconds), StringComparison.Ordinal) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Secret is outside [MinimumLength, MaximumLength].")]
  public void Given_SecretOutsideBounds_When_Validate_Then_Invalid()
  {
    CreateTokenPayload tooShort = new() { Secret = new string('a', SigningKey.MinimumLength - 1) };
    CreateTokenPayload tooLong = new() { Secret = new string('a', SigningKey.MaximumLength + 1) };

    ValidationResult shortResult = _validator.Validate(tooShort);
    ValidationResult longResult = _validator.Validate(tooLong);

    Assert.False(shortResult.IsValid);
    Assert.Contains(shortResult.Errors, e => e.PropertyName == nameof(CreateTokenPayload.Secret) && e.ErrorCode == "LengthValidator");
    Assert.False(longResult.IsValid);
    Assert.Contains(longResult.Errors, e => e.PropertyName == nameof(CreateTokenPayload.Secret) && e.ErrorCode == "LengthValidator");
  }

  [Fact(DisplayName = "Validate: it should ignore Secret validation when Secret is null or whitespace.")]
  public void Given_WhitespaceSecret_When_Validate_Then_Valid()
  {
    CreateTokenPayload payload = new() { Secret = "   " };

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when Email is provided with an invalid address.")]
  public void Given_InvalidEmail_When_Validate_Then_Invalid()
  {
    CreateTokenPayload payload = new() { Email = new EmailPayload("not-an-email") };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName.StartsWith(nameof(CreateTokenPayload.Email), StringComparison.Ordinal));
  }

  [Fact(DisplayName = "Validate: it should fail when any Claim in Claims is invalid.")]
  public void Given_InvalidClaim_When_Validate_Then_Invalid()
  {
    CreateTokenPayload payload = new()
    {
      Claims = [new ClaimDto("valid_name", "value"), new ClaimDto("", "")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName.StartsWith(nameof(CreateTokenPayload.Claims), StringComparison.Ordinal));
  }

  [Theory(DisplayName = "Validate: it should fail when Algorithm is not permitted.")]
  [InlineData("none")]
  [InlineData("RS256")]
  [InlineData("HS257")]
  public void Given_UnknownAlgorithm_When_Validate_Then_Invalid(string algorithm)
  {
    CreateTokenPayload payload = new() { Algorithm = algorithm };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTokenPayload.Algorithm) && e.ErrorCode == "TokenAlgorithmValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Algorithm exceeds the maximum length.")]
  public void Given_AlgorithmTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    CreateTokenPayload payload = new() { Algorithm = "HS2567" };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateTokenPayload.Algorithm) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when LifetimeSeconds is at the maximum.")]
  public void Given_MaximumLifetimeSeconds_When_Validate_Then_Valid()
  {
    CreateTokenPayload payload = new() { LifetimeSeconds = 365 * 24 * 60 * 60 };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when LifetimeSeconds exceeds the maximum.")]
  public void Given_LifetimeSecondsTooLarge_When_Validate_Then_InclusiveBetweenValidator()
  {
    CreateTokenPayload payload = new() { LifetimeSeconds = 365 * 24 * 60 * 60 + 1 };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName.StartsWith(nameof(CreateTokenPayload.LifetimeSeconds), StringComparison.Ordinal) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Audience or Issuer exceeds Url.MaximumLength.")]
  public void Given_AudienceOrIssuerTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    CreateTokenPayload tooLongAudience = new() { Audience = new string('a', Url.MaximumLength + 1) };
    CreateTokenPayload tooLongIssuer = new() { Issuer = new string('b', Url.MaximumLength + 1) };

    Assert.Contains(_validator.Validate(tooLongAudience).Errors, e => e.PropertyName == nameof(CreateTokenPayload.Audience) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(_validator.Validate(tooLongIssuer).Errors, e => e.PropertyName == nameof(CreateTokenPayload.Issuer) && e.ErrorCode == "MaximumLengthValidator");
  }
}
