using Krakenar.Client;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class NotFoundE2ETests : E2ETests
{
  public NotFoundE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Controller NotFound should return an empty 404 without ProblemDetails error.")]
  public async Task Given_MissingUser_When_Read_Then_EmptyNotFound()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Guid id = Guid.Parse("00000000-0000-0000-0000-000000000099");
    Uri requestUri = new($"/api/users/{id}", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    Assert.Null(response.Headers.Location);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problemDetails.Type);
    Assert.Equal("Not Found", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.NotFound, problemDetails.Status);
    Assert.True(string.IsNullOrWhiteSpace(problemDetails.Detail));
    Assert.Null(problemDetails.Error);

    using HttpClient httpClient = new();
    UserClient users = new(httpClient, KrakenarSettings);
    UserDto? user = await users.ReadAsync(id, uniqueName: null, customIdentifier: null, RequestOptions);
    Assert.Null(user);
  }
}
