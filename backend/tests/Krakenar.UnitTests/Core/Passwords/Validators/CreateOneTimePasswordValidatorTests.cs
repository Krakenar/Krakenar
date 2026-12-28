using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;

namespace Krakenar.Core.Passwords.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOneTimePasswordValidatorTests
{
  private readonly CreateOneTimePasswordValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a minimal valid payload.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    CreateOneTimePasswordPayload payload = new()
    {
      Length = 6,
      MaximumAttempts = 3,
      ExpiresOn = DateTime.UtcNow.AddMinutes(5)
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when Length is negative.")]
  public void Given_NegativeLength_When_Validate_Then_Invalid()
  {
    ValidationResult result = _validator.Validate(new CreateOneTimePasswordPayload { Length = -1, MaximumAttempts = 1 });

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOneTimePasswordPayload.Length) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when MaximumAttempts is zero.")]
  public void Given_ZeroMaximumAttempts_When_Validate_Then_Invalid()
  {
    ValidationResult result = _validator.Validate(new CreateOneTimePasswordPayload { Length = 6, MaximumAttempts = 0 });

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOneTimePasswordPayload.MaximumAttempts));
  }

  [Fact(DisplayName = "Validate: it should fail when ExpiresOn is in the past.")]
  public void Given_PastExpiresOn_When_Validate_Then_FutureValidator()
  {
    CreateOneTimePasswordPayload payload = new()
    {
      Length = 6,
      MaximumAttempts = 1,
      ExpiresOn = DateTime.UtcNow.AddMinutes(-1)
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName.Contains(nameof(CreateOneTimePasswordPayload.ExpiresOn), StringComparison.Ordinal));
  }

  [Fact(DisplayName = "Validate: it should fail when a custom attribute key is invalid.")]
  public void Given_InvalidCustomAttribute_When_Validate_Then_Invalid()
  {
    CreateOneTimePasswordPayload payload = new()
    {
      Length = 6,
      MaximumAttempts = 1,
      CustomAttributes = { ["1purpose"] = "login" }
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName.Contains("Key") && e.ErrorCode == "IdentifierValidator");
  }
}