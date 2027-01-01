using Krakenar.Host.Models.Account;
using Krakenar.Web.Models.Authentication;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.EndToEnd)]
public class AccessRequirementsE2ETests : E2ETests
{
  public AccessRequirementsE2ETests() : base()
  {
  }

  [Theory(DisplayName = "Public GET routes should succeed without credentials.")]
  [InlineData("/api")]
  [InlineData("/health")]
  [InlineData("/health/live")]
  [InlineData("/health/ready")]
  [InlineData("/admin")]
  [InlineData("/api/contents/published")]
  public async Task Given_NoCredentials_When_PublicGet_Then_Success(string path)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
  }

  [Fact(DisplayName = "Protected routes should return 401 Unauthorized without credentials.")]
  public async Task Given_NoCredentials_When_ProtectedGet_Then_Unauthorized()
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.True(string.IsNullOrWhiteSpace(content));
  }

  [Fact(DisplayName = "Unknown API routes should return 404 Not Found without credentials.")]
  public async Task Given_NoCredentials_When_UnknownApiRoute_Then_NotFound()
  {
    Uri requestUri = new("/api/this-route-does-not-exist", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
  }

  [Fact(DisplayName = "Unknown non-GET routes should return 404 Not Found without credentials.")]
  public async Task Given_NoCredentials_When_UnknownNonGetRoute_Then_NotFound()
  {
    Uri requestUri = new("/404", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
  }

  [Fact(DisplayName = "Sign-in should remain reachable without credentials.")]
  public async Task Given_NoCredentials_When_SignIn_Then_NotChallengedByFallbackPolicy()
  {
    Uri requestUri = new("/api/sign/in", UriKind.Relative);
    using HttpResponseMessage response = await HttpClient.PostAsJsonAsync(requestUri, new SignInAccountPayload(string.Empty, string.Empty));
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
  }

  [Fact(DisplayName = "Token issuance should remain reachable without credentials.")]
  public async Task Given_NoCredentials_When_GetToken_Then_NotChallengedByFallbackPolicy()
  {
    Uri requestUri = new("/api/auth/token", UriKind.Relative);
    using HttpResponseMessage response = await HttpClient.PostAsJsonAsync(requestUri, new GetTokenPayload());
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
  }
}
