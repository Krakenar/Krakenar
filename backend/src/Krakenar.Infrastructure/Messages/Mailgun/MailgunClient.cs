using Krakenar.Contracts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Infrastructure.Messages.Mailgun;

internal sealed class MailgunClient : MessageClient, IMessageClient
{
  private const string SendMailUrl = "https://api.mailgun.net/v3/{DomainName}/messages";

  private readonly IEncryptionManager _encryptionManager;

  public MailgunClient(IEncryptionManager encryptionManager, HttpClient httpClient, TimeoutSettings timeouts) : base(httpClient, timeouts)
  {
    _encryptionManager = encryptionManager;
  }

  public async Task<IReadOnlyDictionary<string, string>> SendAsync(Message message, Sender sender, CancellationToken cancellationToken)
  {
    MailgunSettings settings = (MailgunSettings)sender.Settings;

    Uri requestUri = new(SendMailUrl.Replace("{DomainName}", settings.DomainName), UriKind.Absolute);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);

    MultipartFormDataContent content = MailgunHelper.CreateContent(message, sender, _encryptionManager.Decrypt(message.Body.Text));
    request.Content = content;

    string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"api:{_encryptionManager.Decrypt(settings.ApiKey)}"));
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, credentials);

    return await SendAsync(request, cancellationToken);
  }
}
