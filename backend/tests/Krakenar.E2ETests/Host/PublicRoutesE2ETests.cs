using Krakenar.Host.Models.Index;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.EndToEnd)]
public class PublicRoutesE2ETests : E2ETests
{
  public PublicRoutesE2ETests() : base()
  {
  }

  [Fact(DisplayName = "API index should return the current version.")]
  public async Task Given_API_When_Index_Then_ApiVersion()
  {
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();

    ApiVersion? apiVersion = await response.Content.ReadFromJsonAsync<ApiVersion>(SerializerOptions);
    Assert.NotNull(apiVersion);
    Assert.NotEmpty(apiVersion.Title);
    Assert.NotEmpty(apiVersion.Version);
  }

  [Fact(DisplayName = "Health checks should return Healthy.")]
  public async Task Given_API_When_Health_Then_Healthy()
  {
    Uri requestUri = new("/health", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();

    string content = await response.Content.ReadAsStringAsync();
    Assert.Equal("Healthy", content);
  }

  [Fact(DisplayName = "Swagger should return Swagger UI.")]
  public async Task Given_API_When_Swagger_Then_Swagger()
  {
    Uri requestUri = new("/swagger/index.html", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();

    string content = await response.Content.ReadAsStringAsync();
    Assert.NotEmpty(content);
  }
}
