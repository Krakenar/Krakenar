using Krakenar.Contracts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Infrastructure.Messages.SendGrid;

internal sealed class SendGridClient : MessageClient, IMessageClient
{
  private static readonly Uri _sendMailUri = new("https://api.sendgrid.com/v3/mail/send", UriKind.Absolute);

  private readonly IEncryptionManager _encryptionManager;

  public SendGridClient(IEncryptionManager encryptionManager, HttpClient httpClient, TimeoutSettings timeouts) : base(httpClient, timeouts)
  {
    _encryptionManager = encryptionManager;
  }

  public async Task<IReadOnlyDictionary<string, string>> SendAsync(Message message, Sender sender, CancellationToken cancellationToken)
  {
    SendGridSettings settings = (SendGridSettings)sender.Settings;

    using HttpRequestMessage request = new(HttpMethod.Post, _sendMailUri);

    SendMailPayload payload = SendMailPayload.Create(message, sender, _encryptionManager.Decrypt(message.Body.Text));
    request.Content = JsonContent.Create(payload);

    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, _encryptionManager.Decrypt(settings.ApiKey));

    return await SendAsync(request, cancellationToken);
  }
}
