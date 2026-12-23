using Krakenar.Contracts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Krakenar.Infrastructure.Messages.SendGrid;

internal sealed class SendGridClient : IMessageClient
{
  private static readonly Uri _sendMailUri = new("https://api.sendgrid.com/v3/mail/send", UriKind.Absolute);

  private readonly IEncryptionManager _encryptionManager;
  private readonly HttpClient _httpClient;

  public SendGridClient(IEncryptionManager encryptionManager, HttpClient httpClient)
  {
    _encryptionManager = encryptionManager;
    _httpClient = httpClient;
  }

  public async Task<IReadOnlyDictionary<string, string>> SendAsync(Message message, Sender sender, CancellationToken cancellationToken)
  {
    SendGridSettings settings = (SendGridSettings)sender.Settings;

    SendMailPayload payload = SendMailPayload.Create(message, sender);
    foreach (ContentPayload content in payload.Contents)
    {
      content.Value = _encryptionManager.Decrypt(content.Value);
    }

    using HttpRequestMessage request = new(HttpMethod.Post, _sendMailUri);
    request.Content = JsonContent.Create(payload);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, _encryptionManager.Decrypt(settings.ApiKey));

    using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
    IReadOnlyDictionary<string, string> data = await response.GetDataAsync(cancellationToken);

    if (!response.IsSuccessStatusCode)
    {
      throw new MessageSendingException(data);
    }

    return data;
  }
}
