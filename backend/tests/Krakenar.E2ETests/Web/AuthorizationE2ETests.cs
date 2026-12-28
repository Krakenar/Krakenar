using Krakenar.Client;
using Krakenar.Contracts;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class AuthorizationE2ETests : E2ETests
{
  public AuthorizationE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Authorize endpoints should return 401 Unauthorized without credentials.")]
  public async Task Given_NoCredentials_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.True(string.IsNullOrWhiteSpace(content));
  }

  [Fact(DisplayName = "Invalid Basic credentials should return 401 Unauthorized.")]
  public async Task Given_InvalidBasic_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    Credentials credentials = new(KrakenarSettings.Basic.Username.Trim(), "wrong");
    await AssertUnauthorizedAsync(Schemes.Basic, credentials.Encode(), "IncorrectUserPassword", "Incorrect User Password",
      "The specified password did not match the user.");
  }

  [Fact(DisplayName = "Invalid Bearer token should return 401 Unauthorized.")]
  public async Task Given_InvalidBearer_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    await AssertUnauthorizedAsync(Schemes.Bearer, "not-a-valid-token", "InvalidToken", "Invalid Token",
      "The specified token is not valid.");
  }

  [Fact(DisplayName = "Invalid API key should return 401 Unauthorized.")]
  public async Task Given_InvalidApiKey_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    await AssertUnauthorizedAsync(Schemes.Bearer, $"KK.{new string('a', 22)}.{new string('b', 43)}", "InvalidXApiKey", "Invalid X Api Key",
      "The specified API key is not valid.");
  }

  [Theory(DisplayName = "Malformed Authorization header should return an empty 401 Unauthorized.")]
  [InlineData("Basic !!!")]
  [InlineData("NotAScheme")]
  public async Task Given_MalformedAuthorization_When_AuthorizeEndpoint_Then_EmptyUnauthorized(string authorization)
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    Assert.True(request.Headers.TryAddWithoutValidation("Authorization", authorization));

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.True(string.IsNullOrWhiteSpace(content));
  }

  [Fact(DisplayName = "Multiple Authorization headers should return an empty 401 Unauthorized.")]
  public async Task Given_MultipleAuthorizationHeaders_When_AuthorizeEndpoint_Then_EmptyUnauthorized()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    Assert.NotNull(HttpClient.BaseAddress);

    RawHttpResponse response = await RawHttp.GetAsync(HttpClient.BaseAddress, "/api/configuration",
    [
      new("Authorization", $"{Schemes.Basic} {KrakenarSettings.Basic.Encode()}"),
      new("Authorization", $"{Schemes.Bearer} other-token")
    ]);
    Assert.Equal((int)HttpStatusCode.Unauthorized, response.StatusCode);
    Assert.True(string.IsNullOrWhiteSpace(response.Body));
  }

  private async Task AssertUnauthorizedAsync(string scheme, string parameter, string code, string title, string detail)
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(scheme, parameter);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.2", problemDetails.Type);
    Assert.Equal(title, problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.Unauthorized, problemDetails.Status);
    Assert.Equal(detail, problemDetails.Detail);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal(code, problemDetails.Error.Code);
    Assert.Equal(detail, problemDetails.Error.Message);
  }
}
