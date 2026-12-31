namespace Krakenar.Infrastructure.Messages;

internal abstract class MessageClient
{
  protected virtual IHttpClientFactory HttpClientFactory { get; }

  protected MessageClient(IHttpClientFactory httpClientFactory)
  {
    HttpClientFactory = httpClientFactory;
  }

  protected virtual async Task<IReadOnlyDictionary<string, string>> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    using HttpClient httpClient = HttpClientFactory.CreateClient();

    using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
    IReadOnlyDictionary<string, string> data = await response.GetDataAsync(cancellationToken);

    if (!response.IsSuccessStatusCode)
    {
      throw new MessageSendingException(data);
    }

    return data;
  }
}
