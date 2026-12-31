using Krakenar.Contracts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Infrastructure.Messages.Twilio;

internal sealed class TwilioClient : MessageClient, IMessageClient
{
  private const string SendSmsUrl = "https://api.twilio.com/2010-04-01/Accounts/{AccountSid}/Messages.json";

  private readonly IEncryptionManager _encryptionManager;

  public TwilioClient(IEncryptionManager encryptionManager, HttpClient httpClient, TimeoutSettings timeouts) : base(httpClient, timeouts)
  {
    _encryptionManager = encryptionManager;
  }

  public async Task<IReadOnlyDictionary<string, string>> SendAsync(Message message, Sender sender, CancellationToken cancellationToken)
  {
    TwilioSettings settings = (TwilioSettings)sender.Settings;

    Uri requestUri = new(SendSmsUrl.Replace("{AccountSid}", settings.AccountSid), UriKind.Absolute);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);

    FormUrlEncodedContent content = TwilioHelper.CreateContent(message, sender, _encryptionManager.Decrypt(message.Body.Text));
    request.Content = content;

    string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join(':', settings.AccountSid, _encryptionManager.Decrypt(settings.AuthenticationToken))));
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, credentials);

    return await SendAsync(request, cancellationToken);
  }
}
