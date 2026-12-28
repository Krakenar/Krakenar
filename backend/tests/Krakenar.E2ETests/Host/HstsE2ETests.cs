namespace Krakenar.Host;

[Collection(nameof(AlternateHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class HstsE2ETests : E2ETests
{
  private readonly AlternateHostFixture _alternateHost;

  public HstsE2ETests(AlternateHostFixture alternateHost) : base()
  {
    _alternateHost = alternateHost;
  }

  [Fact(DisplayName = "HTTPS responses for a public host should include the default HSTS header.")]
  public async Task Given_PublicHost_When_HttpsApi_Then_HstsHeader()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    using HttpRequestMessage request = new(HttpMethod.Get, new Uri("/api", UriKind.Relative));
    request.Headers.Host = "krakenar.example";

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.Equal("max-age=2592000", Assert.Single(response.Headers.GetValues("Strict-Transport-Security")));
  }

  [Fact(DisplayName = "HTTPS responses for loopback should omit HSTS by default.")]
  public async Task Given_LoopbackHost_When_HttpsApi_Then_HstsHeaderAbsent()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    using HttpRequestMessage request = new(HttpMethod.Get, new Uri("/api", UriKind.Relative));

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.False(response.Headers.Contains("Strict-Transport-Security"));
  }

  [Fact(DisplayName = "HTTP responses should omit HSTS.")]
  public async Task Given_PublicHost_When_HttpApi_Then_HstsHeaderAbsent()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpBaseAddress, allowAutoRedirect: false);
    using HttpRequestMessage request = new(HttpMethod.Get, new Uri("/api", UriKind.Relative));
    request.Headers.Host = "krakenar.example";

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
    Assert.False(response.Headers.Contains("Strict-Transport-Security"));
  }
}
