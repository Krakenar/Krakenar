using System.Net;

namespace Krakenar.Client;

internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
  public HttpRequestMessage? LastRequest { get; private set; }
  public string? LastRequestBody { get; private set; }
  public CancellationToken LastCancellationToken { get; private set; }
  public Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> Handler { get; set; }

  public StubHttpMessageHandler()
  {
    Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("{}", Encoding.UTF8, "application/json")
    };
  }

  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
  {
    LastRequest = request;
    LastCancellationToken = cancellationToken;
    if (request.Content is not null)
    {
      LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
    }

    cancellationToken.ThrowIfCancellationRequested();
    return Handler(request, cancellationToken);
  }
}
