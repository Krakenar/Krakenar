using FluentValidation.Results;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class TwilioSettingsValidatorTests
{
  private const int EncryptedMaximumLength = byte.MaxValue * 2;
  private readonly TwilioSettingsValidator _validator = new();
  private readonly TwilioSettingsValidator _encryptedValidator = new(encrypted: true);

  [Fact(DisplayName = "Validate: it should succeed at the maximum lengths.")]
  public void Given_MaximumLengths_When_Validate_Then_Valid()
  {
    TwilioSettingsDto settings = new(new string('a', byte.MaxValue), new string('b', byte.MaxValue));

    Assert.True(_validator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when AccountSid or AuthenticationToken exceeds the maximum length.")]
  public void Given_FieldsTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    TwilioSettingsDto settings = new(new string('a', byte.MaxValue + 1), new string('b', byte.MaxValue + 1));

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ITwilioSettings.AccountSid) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ITwilioSettings.AuthenticationToken) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when encrypted AuthenticationToken is at twice the maximum length.")]
  public void Given_EncryptedMaximumAuthenticationTokenLength_When_Validate_Then_Valid()
  {
    TwilioSettingsDto settings = new(new string('a', byte.MaxValue), new string('b', EncryptedMaximumLength));

    Assert.True(_encryptedValidator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when encrypted AuthenticationToken exceeds twice the maximum length, or AccountSid exceeds the plaintext maximum.")]
  public void Given_EncryptedFieldsTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    TwilioSettingsDto settings = new(new string('a', byte.MaxValue + 1), new string('b', EncryptedMaximumLength + 1));

    ValidationResult result = _encryptedValidator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ITwilioSettings.AccountSid) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ITwilioSettings.AuthenticationToken) && e.ErrorCode == "MaximumLengthValidator");
  }
}
