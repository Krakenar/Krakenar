using FluentValidation.Results;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class MailgunSettingsValidatorTests
{
  private const int EncryptedMaximumLength = byte.MaxValue * 2;
  private readonly MailgunSettingsValidator _validator = new();
  private readonly MailgunSettingsValidator _encryptedValidator = new(encrypted: true);

  [Fact(DisplayName = "Validate: it should succeed at the maximum lengths.")]
  public void Given_MaximumLengths_When_Validate_Then_Valid()
  {
    MailgunSettingsDto settings = new(new string('a', byte.MaxValue), new string('b', byte.MaxValue));

    Assert.True(_validator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when ApiKey or DomainName exceeds the maximum length.")]
  public void Given_FieldsTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    MailgunSettingsDto settings = new(new string('a', byte.MaxValue + 1), new string('b', byte.MaxValue + 1));

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IMailgunSettings.ApiKey) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IMailgunSettings.DomainName) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when encrypted ApiKey is at twice the maximum length.")]
  public void Given_EncryptedMaximumApiKeyLength_When_Validate_Then_Valid()
  {
    MailgunSettingsDto settings = new(new string('a', EncryptedMaximumLength), new string('b', byte.MaxValue));

    Assert.True(_encryptedValidator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when encrypted ApiKey exceeds twice the maximum length, or DomainName exceeds the plaintext maximum.")]
  public void Given_EncryptedFieldsTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    MailgunSettingsDto settings = new(new string('a', EncryptedMaximumLength + 1), new string('b', byte.MaxValue + 1));

    ValidationResult result = _encryptedValidator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IMailgunSettings.ApiKey) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(IMailgunSettings.DomainName) && e.ErrorCode == "MaximumLengthValidator");
  }
}
