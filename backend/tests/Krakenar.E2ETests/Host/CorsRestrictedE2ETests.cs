namespace Krakenar.Host;

[Collection(nameof(CorsRestrictedHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class CorsRestrictedE2ETests : E2ETests
{
  private readonly CorsRestrictedHostFixture _corsRestrictedHost;

  public CorsRestrictedE2ETests(CorsRestrictedHostFixture corsRestrictedHost) : base()
  {
    _corsRestrictedHost = corsRestrictedHost;
  }

  [Fact(DisplayName = "CORS preflight should allow the configured method and header.")]
  public async Task Given_AllowedMethodAndHeader_When_Preflight_Then_CorsHeadersPresent()
  {
    using HttpResponseMessage response = await SendPreflightAsync("GET", "authorization");
    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(AlternateHost.AllowedOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    Assert.Contains("GET", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Methods")));
    Assert.Contains("authorization", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
    Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
  }

  [Theory(DisplayName = "CORS preflight should omit a method or header missing from the configured lists.")]
  [InlineData("POST", "authorization")]
  [InlineData("GET", "x-custom")]
  public async Task Given_DisallowedMethodOrHeader_When_Preflight_Then_ConfiguredListsReturned(string method, string header)
  {
    using HttpResponseMessage response = await SendPreflightAsync(method, header);
    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal(AlternateHost.AllowedOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    string allowedMethods = Assert.Single(response.Headers.GetValues("Access-Control-Allow-Methods"));
    string allowedHeaders = Assert.Single(response.Headers.GetValues("Access-Control-Allow-Headers"));
    Assert.Equal("GET", allowedMethods);
    Assert.Equal("authorization", allowedHeaders, StringComparer.OrdinalIgnoreCase);
    if (!method.Equals("GET", StringComparison.OrdinalIgnoreCase))
    {
      Assert.DoesNotContain(method, allowedMethods, StringComparison.OrdinalIgnoreCase);
    }
    if (!header.Equals("authorization", StringComparison.OrdinalIgnoreCase))
    {
      Assert.DoesNotContain(header, allowedHeaders, StringComparison.OrdinalIgnoreCase);
    }
  }

  private async Task<HttpResponseMessage> SendPreflightAsync(string method, string header)
  {
    using HttpClient httpClient = _corsRestrictedHost.Host.CreateClient(_corsRestrictedHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Options, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", AlternateHost.AllowedOrigin);
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", method);
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", header);
    return await httpClient.SendAsync(request);
  }
}
