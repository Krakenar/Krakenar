using FluentValidation;
using Krakenar.Infrastructure.Encryption;
using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure;

[Trait(Traits.Category, Categories.Unit)]
public class FluentValidationOptionsValidatorTests
{
  private readonly FluentValidationOptionsValidator<EncryptionSettings> _validator = new(new EncryptionSettings.Validator());

  [Fact(DisplayName = "Validate: it should succeed when options pass FluentValidation.")]
  public void Given_ValidOptions_When_Validate_Then_Success()
  {
    EncryptionSettings options = new()
    {
      Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(EncryptionSettings.KeySize))
    };

    ValidateOptionsResult result = _validator.Validate(name: "Encryption", options);

    Assert.False(result.Failed);
    Assert.True(result.Succeeded);
  }

  [Fact(DisplayName = "Validate: it should fail with FluentValidation error messages when options are invalid.")]
  public void Given_InvalidOptions_When_Validate_Then_FailedWithMessages()
  {
    EncryptionSettings options = new() { Key = "not-a-valid-key" };

    ValidateOptionsResult result = _validator.Validate(name: null, options);

    Assert.True(result.Failed);
    Assert.NotNull(result.Failures);
    Assert.NotEmpty(result.Failures);
    Assert.Contains(result.Failures, failure => failure.Contains("encryption key", StringComparison.OrdinalIgnoreCase)
      || failure.Contains("Key", StringComparison.OrdinalIgnoreCase));
  }

  [Fact(DisplayName = "Validate: it should fail when the key is empty.")]
  public void Given_EmptyKey_When_Validate_Then_Failed()
  {
    EncryptionSettings options = new() { Key = string.Empty };

    ValidateOptionsResult result = _validator.Validate("Encryption", options);

    Assert.True(result.Failed);
    Assert.NotEmpty(result.Failures!);
  }
}
