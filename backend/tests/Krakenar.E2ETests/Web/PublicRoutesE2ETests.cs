namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class PublicRoutesE2ETests : E2ETests
{
  public PublicRoutesE2ETests() : base()
  {
  }

  [Fact(DisplayName = "404 Not Found should be redirected to frontend app.")]
  public async Task Given_API_When_NotFound_Then_Redirected()
  {
    using HttpClientHandler handler = new()
    {
      AllowAutoRedirect = false
    };
    using HttpClient httpClient = CreateHttpClient(handler);

    Uri requestUri = new("/404", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

    Assert.True(response.Headers.TryGetValues("Location", out IEnumerable<string>? locations));
    Assert.Equal("/admin/404", locations.Single());
  }

  [Fact(DisplayName = "404 redirect should preserve the request query string.")]
  public async Task Given_NotFound_When_QueryString_Then_RedirectPreservesQuery()
  {
    using HttpClientHandler handler = new()
    {
      AllowAutoRedirect = false
    };
    using HttpClient httpClient = CreateHttpClient(handler);

    Uri requestUri = new("/missing?foo=bar&x=1", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

    Assert.True(response.Headers.TryGetValues("Location", out IEnumerable<string>? locations));
    Assert.Equal("/admin/missing?foo=bar&x=1", locations.Single());
  }

  [Fact(DisplayName = "API 404 responses should not be redirected to the frontend app.")]
  public async Task Given_ApiNotFound_When_Get_Then_NotRedirected()
  {
    await AssertNotRedirectedAsync(HttpMethod.Get, "/api/this-route-does-not-exist", HttpStatusCode.NotFound);
  }

  [Fact(DisplayName = "Admin routes should not be redirected by the not-found middleware.")]
  public async Task Given_AdminRoute_When_Get_Then_NotRedirected()
  {
    using HttpClientHandler handler = new()
    {
      AllowAutoRedirect = false
    };
    using HttpClient httpClient = CreateHttpClient(handler);

    Uri requestUri = new("/admin/missing-page", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    using HttpResponseMessage response = await httpClient.SendAsync(request);

    Assert.NotEqual(HttpStatusCode.Redirect, response.StatusCode);
    Assert.Null(response.Headers.Location);
    response.EnsureSuccessStatusCode();
  }

  [Theory(DisplayName = "Non-GET 404 responses should not be redirected to the frontend app.")]
  [InlineData("HEAD")]
  [InlineData("POST")]
  public async Task Given_NotFound_When_NonGet_Then_NotRedirected(string method)
  {
    await AssertNotRedirectedAsync(new HttpMethod(method), "/404", HttpStatusCode.NotFound);
  }

  [Fact(DisplayName = "Static files should be downloaded.")]
  public async Task Given_API_When_StaticFiles_Then_Downloaded()
  {
    Uri requestUri = new("/assets/index.js", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();

    string content = await response.Content.ReadAsStringAsync();
    Assert.NotEmpty(content);
  }

  private async Task AssertNotRedirectedAsync(HttpMethod method, string path, HttpStatusCode expectedStatusCode)
  {
    using HttpClientHandler handler = new()
    {
      AllowAutoRedirect = false
    };
    using HttpClient httpClient = CreateHttpClient(handler);

    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(method, requestUri);
    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(expectedStatusCode, response.StatusCode);
    Assert.Null(response.Headers.Location);
  }

  private HttpClient CreateHttpClient(HttpClientHandler handler)
  {
    HttpClient httpClient = new(handler);
    if (!string.IsNullOrWhiteSpace(KrakenarSettings.BaseUrl))
    {
      httpClient.BaseAddress = new Uri(KrakenarSettings.BaseUrl.Trim(), UriKind.Absolute);
    }
    return httpClient;
  }
}
