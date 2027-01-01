using Krakenar.Client;
using Krakenar.Contracts;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class RouteParameterE2ETests : E2ETests
{
  public RouteParameterE2ETests() : base()
  {
  }

  [Theory(DisplayName = "Overly long route or query parameters should return 400 Bad Request.")]
  [InlineData("GET", "/api/users/name:{0}", 256, true)]
  [InlineData("GET", "/api/users/identifier/key:{0}/value:id", 256, true)]
  [InlineData("GET", "/api/users/identifier/key:id/value:{0}", 256, true)]
  [InlineData("GET", "/api/roles/name:{0}", 256, true)]
  [InlineData("GET", "/api/templates/name:{0}", 256, true)]
  [InlineData("GET", "/api/fields/types/name:{0}", 256, true)]
  [InlineData("GET", "/api/contents/types/name:{0}", 256, true)]
  [InlineData("GET", "/api/realms/slug:{0}", 256, true)]
  [InlineData("GET", "/api/languages/locale:{0}", 17, true)]
  [InlineData("DELETE", "/api/contents/00000000-0000-0000-0000-000000000001?language={0}", 17, true)]
  [InlineData("GET", "/api/contents/types/{0}/published/name:home", 256, false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:{0}", 256, false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:home?language={0}", 17, false)]
  [InlineData("PUT", "/api/keys/00000000-0000-0000-0000-000000000001/roles/{0}", 256, true)]
  [InlineData("DELETE", "/api/keys/00000000-0000-0000-0000-000000000001/roles/{0}", 256, true)]
  [InlineData("DELETE", "/api/users/00000000-0000-0000-0000-000000000001/roles/{0}", 256, true)]
  public async Task Given_OverlyLongParameter_When_Request_Then_BadRequest(string method, string pathFormat, int length, bool authenticate)
  {
    using HttpResponseMessage response = await SendAsync(method, string.Format(CultureInfo.InvariantCulture, pathFormat, new string('a', length)), authenticate);
    await AssertBadRequestAsync(response);
  }

  [Theory(DisplayName = "Invalid route or query parameter formats should return 400 Bad Request.")]
  [InlineData("GET", "/api/users/identifier/key:1abc/value:id", true)]
  [InlineData("GET", "/api/contents/types/name:1blog", true)]
  [InlineData("GET", "/api/realms/slug:hello_world", true)]
  [InlineData("GET", "/api/languages/locale:not-a-locale", true)]
  [InlineData("DELETE", "/api/contents/00000000-0000-0000-0000-000000000001?language=not-a-locale", true)]
  [InlineData("GET", "/api/contents/types/1blog/published/name:home", false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:home?language=not-a-locale", false)]
  public async Task Given_InvalidParameterFormat_When_Request_Then_BadRequest(string method, string path, bool authenticate)
  {
    using HttpResponseMessage response = await SendAsync(method, path, authenticate);
    await AssertBadRequestAsync(response);
  }

  [Theory(DisplayName = "Valid route or query parameters should not be rejected for validation.")]
  [InlineData("GET", "/api/users/name:{0}", 255, true)]
  [InlineData("GET", "/api/users/name:missing.user@example.com", 0, true)]
  [InlineData("GET", "/api/realms/slug:{0}", 255, true)]
  [InlineData("GET", "/api/languages/locale:fr-CA", 0, true)]
  [InlineData("GET", "/api/contents/types/{0}/published/name:home", 255, false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:{0}", 255, false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:home?language=fr-CA", 0, false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:home?language=00000000-0000-0000-0000-000000000001", 0, false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:home", 0, false)]
  [InlineData("GET", "/api/contents/types/blog/published/name:home?language=", 0, false)]
  [InlineData("DELETE", "/api/contents/00000000-0000-0000-0000-000000000001", 0, true)]
  [InlineData("DELETE", "/api/contents/00000000-0000-0000-0000-000000000001?language=", 0, true)]
  [InlineData("DELETE", "/api/contents/00000000-0000-0000-0000-000000000001?language=fr-CA", 0, true)]
  [InlineData("DELETE", "/api/contents/00000000-0000-0000-0000-000000000001?language=00000000-0000-0000-0000-000000000001", 0, true)]
  public async Task Given_ValidParameter_When_Request_Then_NotBadRequest(string method, string pathFormat, int length, bool authenticate)
  {
    string path = length > 0 ? string.Format(CultureInfo.InvariantCulture, pathFormat, new string('a', length)) : pathFormat;
    using HttpResponseMessage response = await SendAsync(method, path, authenticate);
    Assert.NotEqual(HttpStatusCode.BadRequest, response.StatusCode);
  }

  private async Task AssertBadRequestAsync(HttpResponseMessage response)
  {
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
  }

  private async Task<HttpResponseMessage> SendAsync(string method, string path, bool authenticate)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(new HttpMethod(method), requestUri);
    if (authenticate)
    {
      Assert.NotNull(KrakenarSettings.Basic);
      request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    }
    return await HttpClient.SendAsync(request);
  }
}
