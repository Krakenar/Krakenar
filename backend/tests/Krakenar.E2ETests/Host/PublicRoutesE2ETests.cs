using Krakenar.Contracts;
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

  [Theory(DisplayName = "Health probes should return Healthy.")]
  [InlineData("/health")]
  [InlineData("/health/live")]
  [InlineData("/health/ready")]
  public async Task Given_API_When_Health_Then_Healthy(string path)
  {
    Uri requestUri = new(path, UriKind.Relative);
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

  [Fact(DisplayName = "Swagger JSON should document X-Realm and X-Subject.")]
  public async Task Given_API_When_SwaggerJson_Then_RealmAndSubjectHeaders()
  {
    Uri requestUri = new("/swagger/v3/swagger.json", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();

    using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    JsonElement root = document.RootElement;
    Assert.Equal("Krakenar API", root.GetProperty("info").GetProperty("title").GetString());
    Assert.Equal("v3.0.0", root.GetProperty("info").GetProperty("version").GetString());

    JsonElement parameters = root.GetProperty("paths").GetProperty("/api/configuration").GetProperty("get").GetProperty("parameters");
    Assert.Contains(parameters.EnumerateArray(), parameter => parameter.GetProperty("name").GetString() == Headers.Realm);
    Assert.Contains(parameters.EnumerateArray(), parameter => parameter.GetProperty("name").GetString() == Headers.Subject);
  }
}
