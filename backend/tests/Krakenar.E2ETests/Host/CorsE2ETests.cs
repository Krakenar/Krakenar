namespace Krakenar.Host;

[Collection(nameof(AlternateHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class CorsE2ETests : E2ETests
{
  private const string Origin = "https://example.com";

  private readonly AlternateHostFixture _alternateHost;

  public CorsE2ETests(AlternateHostFixture alternateHost) : base()
  {
    _alternateHost = alternateHost;
  }

  [Fact(DisplayName = "CORS should not allow a foreign origin on GET requests.")]
  public async Task Given_ForeignOrigin_When_Get_Then_CorsHeadersAbsent()
  {
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", Origin);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    AssertCorsDenied(response);
  }

  [Fact(DisplayName = "CORS preflight should not allow a foreign origin.")]
  public async Task Given_ForeignOrigin_When_Preflight_Then_CorsHeadersAbsent()
  {
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Options, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", Origin);
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "authorization");

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    AssertCorsDenied(response);
  }

  [Fact(DisplayName = "CORS should allow a configured origin on GET requests.")]
  public async Task Given_AllowedOrigin_When_Get_Then_CorsHeadersPresent()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", AlternateHost.AllowedOrigin);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.Equal(AlternateHost.AllowedOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
  }

  [Fact(DisplayName = "CORS preflight should allow a configured origin.")]
  public async Task Given_AllowedOrigin_When_Preflight_Then_CorsHeadersPresent()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Options, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", AlternateHost.AllowedOrigin);
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "authorization");

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(AlternateHost.AllowedOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    Assert.Contains("GET", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Methods")));
    Assert.Contains("authorization", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
    Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
  }

  [Fact(DisplayName = "CORS should not allow an origin missing from the alternate host configuration.")]
  public async Task Given_UnknownOrigin_When_GetAlternateHost_Then_CorsHeadersAbsent()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", "https://other.example");

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    AssertCorsDenied(response);
  }

  private static void AssertCorsDenied(HttpResponseMessage response)
  {
    Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    Assert.False(response.Headers.Contains("Access-Control-Allow-Methods"));
    Assert.False(response.Headers.Contains("Access-Control-Allow-Headers"));
    Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
  }
}
