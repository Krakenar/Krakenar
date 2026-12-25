using Krakenar.Client;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ProblemDetailsE2ETests : E2ETests
{
  public ProblemDetailsE2ETests() : base()
  {
  }

  [Fact(DisplayName = "ProblemDetails should be written as JSON when Accept is text/plain.")]
  public async Task Given_AcceptTextPlain_When_Unauthorized_Then_JsonProblemDetails()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new("/api/users/authenticate", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/plain"));
    request.Content = JsonContent.Create(new AuthenticateUserPayload("admin", "wrong"), mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.2", problemDetails.Type);
    Assert.Equal("Incorrect User Password", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.Unauthorized, problemDetails.Status);
    Assert.Equal("The specified password did not match the user.", problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("IncorrectUserPassword", problemDetails.Error.Code);
  }

  [Fact(DisplayName = "ProblemDetails should default to application/problem+json.")]
  public async Task Given_DefaultAccept_When_Unauthorized_Then_ProblemJson()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new("/api/users/authenticate", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    request.Content = JsonContent.Create(new AuthenticateUserPayload("admin", "wrong"), mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
  }
}
