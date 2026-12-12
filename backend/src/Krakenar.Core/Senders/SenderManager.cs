using Krakenar.Contracts.Senders;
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
  Task<Sender> FindAsync(string idOrKind, string propertyName, CancellationToken cancellationToken = default);
}

public class SenderManager : ISenderManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IEncryptionManager EncryptionManager { get; }
  protected virtual ISenderRepository SenderRepository { get; }

  public SenderManager(IApplicationContext applicationContext, IEncryptionManager encryptionManager, ISenderRepository senderRepository)
  {
    ApplicationContext = applicationContext;
    EncryptionManager = encryptionManager;
    SenderRepository = senderRepository;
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

  public async Task<Sender> FindAsync(string idOrKind, string propertyName, CancellationToken cancellationToken)
  {
    if (Guid.TryParse(idOrKind, out Guid entityId))
    {
      SenderId senderId = new(ApplicationContext.RealmId, entityId);
      Sender? sender = await SenderRepository.LoadAsync(senderId, cancellationToken);
      if (sender is not null)
      {
        return sender;
      }
    }
    else if (Enum.TryParse(idOrKind, ignoreCase: true, out SenderKind kind) && Enum.IsDefined(kind))
    {
      Sender? sender = await SenderRepository.LoadDefaultAsync(kind, cancellationToken);
      if (sender is not null)
      {
        return sender;
      }
    }

    throw new EntityNotFoundException(ApplicationContext.RealmId, Sender.EntityType, idOrKind, propertyName);
  }
}
