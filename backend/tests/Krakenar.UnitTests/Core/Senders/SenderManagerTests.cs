using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Encryption;
using Krakenar.Core.Senders.Settings;
using Moq;

namespace Krakenar.Core.Senders;

[Trait(Traits.Category, Categories.Unit)]
public class SenderManagerTests
{
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly Mock<ISenderRepository> _senderRepository = new();
  private readonly SenderManager _manager;

  public SenderManagerTests()
  {
    _manager = new SenderManager(_applicationContext.Object, _encryptionManager.Object, _senderRepository.Object);
  }

  [Fact(DisplayName = "CreateMailgunSettings: it should encrypt the API key and preserve the domain name.")]
  public void Given_MailgunDto_When_CreateMailgunSettings_Then_ApiKeyEncrypted()
  {
    MailgunSettingsDto dto = new("plain-api-key", "mg.example.com");
    _encryptionManager.Setup(x => x.Encrypt("plain-api-key")).Returns("enc-api-key");

    MailgunSettings settings = _manager.CreateMailgunSettings(dto);

    Assert.Equal("enc-api-key", settings.ApiKey);
    Assert.Equal("mg.example.com", settings.DomainName);
    _encryptionManager.Verify(x => x.Encrypt("plain-api-key"), Times.Once);
  }

  [Fact(DisplayName = "CreateSendGridSettings: it should encrypt the API key.")]
  public void Given_SendGridDto_When_CreateSendGridSettings_Then_ApiKeyEncrypted()
  {
    SendGridSettingsDto dto = new("plain-sg-key");
    _encryptionManager.Setup(x => x.Encrypt("plain-sg-key")).Returns("enc-sg-key");

    SendGridSettings settings = _manager.CreateSendGridSettings(dto);

    Assert.Equal("enc-sg-key", settings.ApiKey);
    _encryptionManager.Verify(x => x.Encrypt("plain-sg-key"), Times.Once);
  }

  [Fact(DisplayName = "CreateSmtpProviderSettings: it should encrypt the password and preserve all other properties.")]
  public void Given_SmtpDto_When_CreateSmtpProviderSettings_Then_PasswordEncrypted()
  {
    SmtpProviderSettingsDto dto = new("smtp.example.com", 587, SmtpSecurityMode.StartTls, "mailer", "plain-pass");
    _encryptionManager.Setup(x => x.Encrypt("plain-pass")).Returns("enc-pass");

    SmtpProviderSettings settings = _manager.CreateSmtpProviderSettings(dto);

    Assert.Equal("smtp.example.com", settings.Host);
    Assert.Equal((ushort)587, settings.Port);
    Assert.Equal(SmtpSecurityMode.StartTls, settings.Security);
    Assert.Equal("mailer", settings.Username);
    Assert.Equal("enc-pass", settings.Password);
    _encryptionManager.Verify(x => x.Encrypt("plain-pass"), Times.Once);
  }

  [Fact(DisplayName = "CreateTwilioSettings: it should encrypt the authentication token and preserve the account SID.")]
  public void Given_TwilioDto_When_CreateTwilioSettings_Then_AuthenticationTokenEncrypted()
  {
    TwilioSettingsDto dto = new("AC1234567890", "plain-token");
    _encryptionManager.Setup(x => x.Encrypt("plain-token")).Returns("enc-token");

    TwilioSettings settings = _manager.CreateTwilioSettings(dto);

    Assert.Equal("AC1234567890", settings.AccountSid);
    Assert.Equal("enc-token", settings.AuthenticationToken);
    _encryptionManager.Verify(x => x.Encrypt("plain-token"), Times.Once);
  }
}
