using FluentValidation.Results;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SmtpProviderSettingsValidatorTests
{
  private const int PasswordMaximumLength = 1024;
  private const int EncryptedPasswordMaximumLength = PasswordMaximumLength * 2;
  private readonly SmtpProviderSettingsValidator _validator = new();
  private readonly SmtpProviderSettingsValidator _encryptedValidator = new(encrypted: true);

  [Fact(DisplayName = "Validate: it should succeed at the maximum lengths.")]
  public void Given_MaximumLengths_When_Validate_Then_Valid()
  {
    SmtpProviderSettingsDto settings = new(
      new string('h', byte.MaxValue),
      587,
      SmtpSecurityMode.StartTls,
      new string('u', byte.MaxValue),
      new string('p', PasswordMaximumLength));

    Assert.True(_validator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when Host, Username, or Password exceeds the maximum length.")]
  public void Given_FieldsTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    SmtpProviderSettingsDto settings = new(
      new string('h', byte.MaxValue + 1),
      587,
      SmtpSecurityMode.StartTls,
      new string('u', byte.MaxValue + 1),
      new string('p', PasswordMaximumLength + 1));

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISmtpProviderSettings.Host) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISmtpProviderSettings.Username) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISmtpProviderSettings.Password) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when encrypted Password is at twice the maximum length.")]
  public void Given_EncryptedMaximumPasswordLength_When_Validate_Then_Valid()
  {
    SmtpProviderSettingsDto settings = new(
      new string('h', byte.MaxValue),
      587,
      SmtpSecurityMode.StartTls,
      new string('u', byte.MaxValue),
      new string('p', EncryptedPasswordMaximumLength));

    Assert.True(_encryptedValidator.Validate(settings).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when encrypted Password exceeds twice the maximum length, or Host and Username exceed the plaintext maximum.")]
  public void Given_EncryptedFieldsTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    SmtpProviderSettingsDto settings = new(
      new string('h', byte.MaxValue + 1),
      587,
      SmtpSecurityMode.StartTls,
      new string('u', byte.MaxValue + 1),
      new string('p', EncryptedPasswordMaximumLength + 1));

    ValidationResult result = _encryptedValidator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISmtpProviderSettings.Host) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISmtpProviderSettings.Username) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(ISmtpProviderSettings.Password) && e.ErrorCode == "MaximumLengthValidator");
  }
}
