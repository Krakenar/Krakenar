using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Encryption;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders;

public interface ISenderManager
{
  MailgunSettings CreateMailgunSettings(IMailgunSettings settings);
  SendGridSettings CreateSendGridSettings(ISendGridSettings settings);
  SmtpProviderSettings CreateSmtpProviderSettings(ISmtpProviderSettings settings);
  TwilioSettings CreateTwilioSettings(ITwilioSettings settings);
}

public class SenderManager : ISenderManager
{
  protected virtual IEncryptionManager EncryptionManager { get; }

  public SenderManager(IEncryptionManager encryptionManager)
  {
    EncryptionManager = encryptionManager;
  }

  public MailgunSettings CreateMailgunSettings(IMailgunSettings settings) => new(EncryptionManager.Encrypt(settings.ApiKey), settings.DomainName);

  public SendGridSettings CreateSendGridSettings(ISendGridSettings settings) => new(EncryptionManager.Encrypt(settings.ApiKey));

  public SmtpProviderSettings CreateSmtpProviderSettings(ISmtpProviderSettings settings) => new(
    settings.Host,
    settings.Port,
    settings.Security,
    settings.Username,
    EncryptionManager.Encrypt(settings.Password));

  public TwilioSettings CreateTwilioSettings(ITwilioSettings settings) => new(settings.AccountSid, EncryptionManager.Encrypt(settings.AuthenticationToken));
}
