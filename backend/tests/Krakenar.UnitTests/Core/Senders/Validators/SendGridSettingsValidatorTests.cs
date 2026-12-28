using FluentValidation.Results;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SendGridSettingsValidatorTests
{
  private const int EncryptedMaximumLength = byte.MaxValue * 2;
  private readonly SendGridSettingsValidator _validator = new();
  private readonly SendGridSettingsValidator _encryptedValidator = new(encrypted: true);

  [Fact(DisplayName = "Validate: it should succeed at the maximum ApiKey length.")]
  public void Given_MaximumApiKeyLength_When_Validate_Then_Valid()
  {
    SendGridSettingsDto settings = new(new string('a', byte.MaxValue));

    Assert.True(_validator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when ApiKey exceeds the maximum length.")]
  public void Given_ApiKeyTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    SendGridSettingsDto settings = new(new string('a', byte.MaxValue + 1));

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISendGridSettings.ApiKey) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when encrypted ApiKey is at twice the maximum length.")]
  public void Given_EncryptedMaximumApiKeyLength_When_Validate_Then_Valid()
  {
    SendGridSettingsDto settings = new(new string('a', EncryptedMaximumLength));

    Assert.True(_encryptedValidator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when encrypted ApiKey exceeds twice the maximum length.")]
  public void Given_EncryptedApiKeyTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    SendGridSettingsDto settings = new(new string('a', EncryptedMaximumLength + 1));

    ValidationResult result = _encryptedValidator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISendGridSettings.ApiKey) && e.ErrorCode == "MaximumLengthValidator");
  }
}
