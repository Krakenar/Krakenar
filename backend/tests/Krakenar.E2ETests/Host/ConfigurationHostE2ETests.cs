using Krakenar.Contracts;
using Krakenar.Host.Models.Index;

namespace Krakenar.Host;

[Collection(nameof(ConfigurationHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class ConfigurationHostE2ETests : E2ETests
{
  private readonly ConfigurationHostFixture _configurationHost;

  public ConfigurationHostE2ETests(ConfigurationHostFixture configurationHost) : base()
  {
    _configurationHost = configurationHost;
  }

  [Fact(DisplayName = "Basic authentication should be rejected when it is disabled.")]
  public async Task Given_BasicDisabled_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    using HttpClient httpClient = _configurationHost.Host.CreateClient(_configurationHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.True(string.IsNullOrWhiteSpace(content));
  }

  [Fact(DisplayName = "Swagger should be unavailable when it is disabled.")]
  public async Task Given_SwaggerDisabled_When_Get_Then_NotFound()
  {
    using HttpClient httpClient = _configurationHost.Host.CreateClient(_configurationHost.Host.HttpsBaseAddress, allowAutoRedirect: false);
    Uri requestUri = new("/swagger/index.html", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.DoesNotContain("swagger-ui", content, StringComparison.OrdinalIgnoreCase);
  }

  [Fact(DisplayName = "Custom admin title and version should be returned by the API index.")]
  public async Task Given_CustomTitleAndVersion_When_Index_Then_ApiVersion()
  {
    using HttpClient httpClient = _configurationHost.Host.CreateClient(_configurationHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();

    ApiVersion? apiVersion = await response.Content.ReadFromJsonAsync<ApiVersion>(SerializerOptions);
    Assert.NotNull(apiVersion);
    Assert.Equal("Krakenar Console", apiVersion.Title);
    Assert.Equal("3.1.4", apiVersion.Version);
  }

  [Fact(DisplayName = "Custom admin base path should serve the frontend application.")]
  public async Task Given_CustomBasePath_When_Get_Then_SpaReturned()
  {
    using HttpClient httpClient = _configurationHost.Host.CreateClient(_configurationHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/console", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

    string content = await response.Content.ReadAsStringAsync();
    Assert.Contains("id=\"krakenar\"", content);
    Assert.Contains("window.KRAKENAR_BASE_URL = \"console\"", content);
    Assert.Contains("window.KRAKENAR_ENABLE_SWAGGER = false", content);
  }

  [Fact(DisplayName = "404 responses should redirect to the custom admin base path.")]
  public async Task Given_CustomBasePath_When_NotFound_Then_Redirected()
  {
    using HttpClient httpClient = _configurationHost.Host.CreateClient(_configurationHost.Host.HttpsBaseAddress, allowAutoRedirect: false);
    Uri requestUri = new("/missing?foo=bar", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    Assert.Equal("/console/missing?foo=bar", response.Headers.Location?.OriginalString);
  }

  [Fact(DisplayName = "CORS should allow any origin when AllowAnyOrigin is enabled.")]
  public async Task Given_AllowAnyOrigin_When_Get_Then_CorsHeadersPresent()
  {
    using HttpClient httpClient = _configurationHost.Host.CreateClient(_configurationHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", "https://anywhere.example");

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.Equal("*", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
  }

  [Fact(DisplayName = "CORS preflight should allow any origin when AllowAnyOrigin is enabled.")]
  public async Task Given_AllowAnyOrigin_When_Preflight_Then_CorsHeadersPresent()
  {
    using HttpClient httpClient = _configurationHost.Host.CreateClient(_configurationHost.Host.HttpsBaseAddress);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Options, requestUri);
    request.Headers.TryAddWithoutValidation("Origin", "https://anywhere.example");
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");
    request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "authorization");

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    Assert.Equal("*", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    Assert.Contains("GET", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Methods")));
    Assert.Contains("authorization", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
    Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
  }
}
