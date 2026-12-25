namespace Krakenar.Host;

[Trait(Traits.Category, Categories.EndToEnd)]
public class HttpsRedirectionE2ETests : E2ETests
{
  public HttpsRedirectionE2ETests() : base()
  {
  }

  [Fact(DisplayName = "HTTP requests should redirect to HTTPS when an HTTPS port is available.")]
  public async Task Given_Http_When_Api_Then_RedirectedToHttpsOrServed()
  {
    using HttpClientHandler handler = new()
    {
      AllowAutoRedirect = false
    };
    using HttpClient httpClient = new(handler);
    if (!string.IsNullOrWhiteSpace(KrakenarSettings.BaseUrl))
    {
      httpClient.BaseAddress = new Uri(KrakenarSettings.BaseUrl.Trim(), UriKind.Absolute);
    }

    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    if (response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect)
    {
      Assert.NotNull(response.Headers.Location);
      Assert.Equal(Uri.UriSchemeHttps, response.Headers.Location.Scheme);
      Assert.Equal("/api", response.Headers.Location.AbsolutePath);
    }
    else
    {
      response.EnsureSuccessStatusCode();
      Assert.Null(response.Headers.Location);
    }
  }
}
