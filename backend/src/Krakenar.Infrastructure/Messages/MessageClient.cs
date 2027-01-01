namespace Krakenar.Infrastructure.Messages;

internal abstract class MessageClient
{
  protected virtual HttpClient HttpClient { get; }

  protected MessageClient(HttpClient httpClient)
  {
    HttpClient = httpClient;
  }

  protected virtual async Task<IReadOnlyDictionary<string, string>> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    using HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken);
    IReadOnlyDictionary<string, string> data = await response.GetDataAsync(cancellationToken);

    if (!response.IsSuccessStatusCode)
    {
      throw new MessageSendingException(data);
    }

    return data;
  }
}
