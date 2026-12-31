namespace Krakenar.Infrastructure.Messages;

internal abstract class MessageClient
{
  private readonly TimeoutSettings _timeouts;

  protected virtual HttpClient HttpClient { get; }

  protected MessageClient(HttpClient httpClient, TimeoutSettings timeouts)
  {
    HttpClient = httpClient;
    _timeouts = timeouts;
  }

  protected virtual async Task<IReadOnlyDictionary<string, string>> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCts.CancelAfter(_timeouts.Http);

    try
    {
      using HttpResponseMessage response = await HttpClient.SendAsync(request, timeoutCts.Token);
      IReadOnlyDictionary<string, string> data = await response.GetDataAsync(timeoutCts.Token);

      if (!response.IsSuccessStatusCode)
      {
        throw new MessageSendingException(data);
      }

      return data;
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      throw new TimeoutException($"The HTTP request timed out after {_timeouts.Http}.");
    }
  }
}
