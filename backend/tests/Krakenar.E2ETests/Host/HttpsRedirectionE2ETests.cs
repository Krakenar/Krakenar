namespace Krakenar.Host;

[Collection(nameof(AlternateHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class HttpsRedirectionE2ETests : E2ETests
{
  private readonly AlternateHostFixture _alternateHost;

  public HttpsRedirectionE2ETests(AlternateHostFixture alternateHost) : base()
  {
    _alternateHost = alternateHost;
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

  [Fact(DisplayName = "HTTP requests should redirect to HTTPS when the alternate host exposes an HTTPS port.")]
  public async Task Given_Http_When_AlternateHostApi_Then_RedirectedToHttps()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpBaseAddress, allowAutoRedirect: false);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
    Assert.NotNull(response.Headers.Location);
    Assert.Equal(Uri.UriSchemeHttps, response.Headers.Location.Scheme);
    Assert.Equal(_alternateHost.Host.HttpsBaseAddress.Port, response.Headers.Location.Port);
    Assert.Equal("/api", response.Headers.Location.AbsolutePath);

    using HttpClient httpsClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    using HttpResponseMessage httpsResponse = await httpsClient.GetAsync(response.Headers.Location);
    httpsResponse.EnsureSuccessStatusCode();
  }
}
