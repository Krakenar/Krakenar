using Krakenar.Client;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class AuthenticateUserE2ETests : E2ETests
{
  public AuthenticateUserE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Authenticate should return 400 Bad Request when the username or password is too long.")]
  public async Task Given_OversizedCredentials_When_Authenticate_Then_BadRequest()
  {
    Uri requestUri = new("/api/users/authenticate", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    Assert.NotNull(KrakenarSettings.Basic);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    request.Content = JsonContent.Create(new AuthenticateUserPayload(new string('a', 256), new string('b', 129)), mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.EndsWith("/api/users/authenticate", problemDetails.Instance);
    Assert.Equal("Validation failed.", problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    AssertValidationFailures(problemDetails.Error, "Username", "Password");
  }
}
