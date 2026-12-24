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
}
