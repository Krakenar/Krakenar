namespace Krakenar.Host;

[Trait(Traits.Category, Categories.EndToEnd)]
public class CorsE2ETests : E2ETests
{
  private const string Origin = "https://example.com";

  public CorsE2ETests() : base()
  {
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

  private static void AssertCorsDenied(HttpResponseMessage response)
  {
    Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    Assert.False(response.Headers.Contains("Access-Control-Allow-Methods"));
    Assert.False(response.Headers.Contains("Access-Control-Allow-Headers"));
    Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
  }
}
