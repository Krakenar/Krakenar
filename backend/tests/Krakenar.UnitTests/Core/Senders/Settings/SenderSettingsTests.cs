using FluentValidation;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Core.Senders.Settings;

[Trait(Traits.Category, Categories.Unit)]
public class SenderSettingsTests
{
  [Fact(DisplayName = "MailgunSettings: it should trim values and set Provider to Mailgun.")]
  public void Given_ValidMailgun_When_Constructed_Then_Trimmed()
  {
    MailgunSettings settings = new("  api-key  ", "  mg.example.com  ");

    Assert.Equal(SenderProvider.Mailgun, settings.Provider);
    Assert.Equal("api-key", settings.ApiKey);
    Assert.Equal("mg.example.com", settings.DomainName);
  }

  [Fact(DisplayName = "MailgunSettings: it should throw ValidationException when ApiKey or DomainName is empty.")]
  public void Given_EmptyMailgunFields_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new MailgunSettings("   ", ""));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(MailgunSettings.ApiKey) && e.ErrorCode == "NotEmptyValidator");
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(MailgunSettings.DomainName) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "MailgunSettings: it should accept encrypted ApiKey at twice the maximum length and reject longer values.")]
  public void Given_MailgunMaximumLength_When_Constructed_Then_BoundaryChecked()
  {
    int encryptedMaximumLength = byte.MaxValue * 2;
    MailgunSettings settings = new(new string('a', encryptedMaximumLength), new string('b', byte.MaxValue));

    Assert.Equal(encryptedMaximumLength, settings.ApiKey.Length);
    Assert.Equal(byte.MaxValue, settings.DomainName.Length);

    ValidationException apiKeyException = Assert.Throws<ValidationException>(() => new MailgunSettings(new string('a', encryptedMaximumLength + 1), "mg.example.com"));
    Assert.Contains(apiKeyException.Errors, e => e.PropertyName == nameof(MailgunSettings.ApiKey) && e.ErrorCode == "MaximumLengthValidator");

    ValidationException domainNameException = Assert.Throws<ValidationException>(() => new MailgunSettings("api-key", new string('b', byte.MaxValue + 1)));
    Assert.Contains(domainNameException.Errors, e => e.PropertyName == nameof(MailgunSettings.DomainName) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "SendGridSettings: it should trim ApiKey and set Provider to SendGrid.")]
  public void Given_ValidSendGrid_When_Constructed_Then_Trimmed()
  {
    SendGridSettings settings = new("  sg-key  ");

    Assert.Equal(SenderProvider.SendGrid, settings.Provider);
    Assert.Equal("sg-key", settings.ApiKey);
  }

  [Fact(DisplayName = "SendGridSettings: it should throw ValidationException when ApiKey is empty.")]
  public void Given_EmptySendGridApiKey_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new SendGridSettings("   "));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SendGridSettings.ApiKey) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "SendGridSettings: it should accept an encrypted ApiKey at twice the maximum length and reject a longer value.")]
  public void Given_SendGridMaximumLength_When_Constructed_Then_BoundaryChecked()
  {
    int encryptedMaximumLength = byte.MaxValue * 2;
    SendGridSettings settings = new(new string('a', encryptedMaximumLength));

    Assert.Equal(encryptedMaximumLength, settings.ApiKey.Length);

    ValidationException exception = Assert.Throws<ValidationException>(() => new SendGridSettings(new string('a', encryptedMaximumLength + 1)));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SendGridSettings.ApiKey) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Theory(DisplayName = "SmtpProviderSettings: it should accept boundary ports and trim string fields.")]
  [InlineData((ushort)0)]
  [InlineData(ushort.MaxValue)]
  public void Given_ValidSmtp_When_Constructed_Then_Trimmed(ushort port)
  {
    SmtpProviderSettings settings = new("  smtp.example.com  ", port, SmtpSecurityMode.StartTls, "  user  ", "  pass  ");

    Assert.Equal(SenderProvider.SmtpProvider, settings.Provider);
    Assert.Equal("smtp.example.com", settings.Host);
    Assert.Equal(port, settings.Port);
    Assert.Equal(SmtpSecurityMode.StartTls, settings.Security);
    Assert.Equal("user", settings.Username);
    Assert.Equal("pass", settings.Password);
  }

  [Theory(DisplayName = "SmtpProviderSettings: it should accept every defined security mode.")]
  [InlineData(SmtpSecurityMode.None)]
  [InlineData(SmtpSecurityMode.Auto)]
  [InlineData(SmtpSecurityMode.SslOnConnect)]
  [InlineData(SmtpSecurityMode.StartTls)]
  [InlineData(SmtpSecurityMode.StartTlsWhenAvailable)]
  public void Given_DefinedSecurityMode_When_Constructed_Then_Preserved(SmtpSecurityMode security)
  {
    SmtpProviderSettings settings = new("smtp.example.com", 587, security, "user", "pass");

    Assert.Equal(security, settings.Security);
  }

  [Fact(DisplayName = "SmtpProviderSettings: it should throw ValidationException for empty fields and invalid Security enum.")]
  public void Given_InvalidSmtp_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(
      () => new SmtpProviderSettings(" ", 587, (SmtpSecurityMode)999, "", "   "));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SmtpProviderSettings.Host) && e.ErrorCode == "NotEmptyValidator");
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SmtpProviderSettings.Security) && e.ErrorCode == "EnumValidator");
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SmtpProviderSettings.Username) && e.ErrorCode == "NotEmptyValidator");
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SmtpProviderSettings.Password) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "SmtpProviderSettings: it should accept encrypted Password at twice the maximum length and reject longer values.")]
  public void Given_SmtpMaximumLengths_When_Constructed_Then_BoundaryChecked()
  {
    int encryptedPasswordMaximumLength = 2048;
    SmtpProviderSettings settings = new(new string('h', byte.MaxValue), 587, SmtpSecurityMode.StartTls, new string('u', byte.MaxValue), new string('p', encryptedPasswordMaximumLength));

    Assert.Equal(byte.MaxValue, settings.Host.Length);
    Assert.Equal(byte.MaxValue, settings.Username.Length);
    Assert.Equal(encryptedPasswordMaximumLength, settings.Password.Length);

    ValidationException passwordException = Assert.Throws<ValidationException>(
      () => new SmtpProviderSettings("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", new string('p', encryptedPasswordMaximumLength + 1)));
    Assert.Contains(passwordException.Errors, e => e.PropertyName == nameof(SmtpProviderSettings.Password) && e.ErrorCode == "MaximumLengthValidator");

    ValidationException hostException = Assert.Throws<ValidationException>(
      () => new SmtpProviderSettings(new string('h', byte.MaxValue + 1), 587, SmtpSecurityMode.StartTls, "user", "pass"));
    Assert.Contains(hostException.Errors, e => e.PropertyName == nameof(SmtpProviderSettings.Host) && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "TwilioSettings: it should trim values and set Provider to Twilio.")]
  public void Given_ValidTwilio_When_Constructed_Then_Trimmed()
  {
    TwilioSettings settings = new("  AC123  ", "  secret  ");

    Assert.Equal(SenderProvider.Twilio, settings.Provider);
    Assert.Equal("AC123", settings.AccountSid);
    Assert.Equal("secret", settings.AuthenticationToken);
  }

  [Fact(DisplayName = "TwilioSettings: it should throw ValidationException when AccountSid or AuthenticationToken is empty.")]
  public void Given_EmptyTwilioFields_When_Constructed_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new TwilioSettings("", "  "));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(TwilioSettings.AccountSid) && e.ErrorCode == "NotEmptyValidator");
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(TwilioSettings.AuthenticationToken) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "TwilioSettings: it should accept encrypted AuthenticationToken at twice the maximum length and reject longer values.")]
  public void Given_TwilioMaximumLength_When_Constructed_Then_BoundaryChecked()
  {
    int encryptedMaximumLength = byte.MaxValue * 2;
    TwilioSettings settings = new(new string('a', byte.MaxValue), new string('b', encryptedMaximumLength));

    Assert.Equal(byte.MaxValue, settings.AccountSid.Length);
    Assert.Equal(encryptedMaximumLength, settings.AuthenticationToken.Length);

    ValidationException tokenException = Assert.Throws<ValidationException>(() => new TwilioSettings("AC123", new string('b', encryptedMaximumLength + 1)));
    Assert.Contains(tokenException.Errors, e => e.PropertyName == nameof(TwilioSettings.AuthenticationToken) && e.ErrorCode == "MaximumLengthValidator");

    ValidationException accountSidException = Assert.Throws<ValidationException>(() => new TwilioSettings(new string('a', byte.MaxValue + 1), "secret"));
    Assert.Contains(accountSidException.Errors, e => e.PropertyName == nameof(TwilioSettings.AccountSid) && e.ErrorCode == "MaximumLengthValidator");
  }
}
