using Bogus;
using FluentValidation;
using Krakenar.Contracts.Sessions;

namespace Krakenar.Core.Sessions.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class RenewSessionValidatorTests
{
  private readonly Faker _faker = new();
  private readonly RenewSessionValidator _validator = new();

  [Fact(DisplayName = "It should accept a payload with a refresh token.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    RenewSessionPayload payload = new(_faker.Random.AlphaNumeric(RefreshToken.EncodedLength), new Dictionary<string, string> { [Key()] = _faker.Lorem.Word() });

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty refresh token.")]
  public void Given_EmptyRefreshToken_When_Validate_Then_NotEmptyValidator()
  {
    RenewSessionPayload payload = new(string.Empty);

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => _validator.ValidateAndThrow(payload));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "RefreshToken");
  }

  [Fact(DisplayName = "It should reject whitespace-only refresh token.")]
  public void Given_WhitespaceRefreshToken_When_Validate_Then_NotEmptyValidator()
  {
    Assert.Contains(_validator.Validate(new RenewSessionPayload("   ")).Errors, error => error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should reject an invalid custom attribute key.")]
  public void Given_InvalidCustomAttribute_When_Validate_Then_Invalid()
  {
    RenewSessionPayload payload = new(_faker.Random.AlphaNumeric(RefreshToken.EncodedLength))
    {
      CustomAttributes = { ["bad key"] = "value" }
    };

    Assert.False(_validator.Validate(payload).IsValid);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
