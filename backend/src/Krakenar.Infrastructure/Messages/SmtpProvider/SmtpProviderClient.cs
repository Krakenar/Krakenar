using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using MailKit;
using MimeKit;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace Krakenar.Infrastructure.Messages.SmtpProvider;

internal sealed class SmtpProviderClient : IMessageClient
{
  private readonly IEncryptionManager _encryptionManager;

  public SmtpProviderClient(IEncryptionManager encryptionManager)
  {
    _encryptionManager = encryptionManager;
  }

  public async Task<IReadOnlyDictionary<string, string>> SendAsync(Message message, Sender sender, CancellationToken cancellationToken)
  {
    SmtpProviderSettings settings = (SmtpProviderSettings)sender.Settings;

    using SmtpClient client = new();
    await client.ConnectAsync(settings.Host, settings.Port, SmtpProviderHelper.GetSecureSocketOptions(settings.Security), cancellationToken);
    await client.AuthenticateAsync(settings.Username, _encryptionManager.Decrypt(settings.Password), cancellationToken);

    MimeMessage mimeMessage = SmtpProviderHelper.ToMimeMessage(message, sender, _encryptionManager.Decrypt(message.Body.Text));
    SendResult result = await client.SendAsync(mimeMessage, cancellationToken);

    await client.DisconnectAsync(quit: true, cancellationToken);

    return new Dictionary<string, string>
    {
      ["Response"] = result.ResponseText,
      ["AcceptedRecipients"] = result.AcceptedRecipients.Count.ToString(),
      ["RejectedRecipients"] = result.RejectedRecipients.Count.ToString()
    }.AsReadOnly();
  }
}
