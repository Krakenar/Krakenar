namespace Krakenar.Infrastructure.Messages;

internal sealed class SilentHttpMessageHandler : HttpMessageHandler
{
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
    return new HttpResponseMessage(HttpStatusCode.OK);
  }
}
