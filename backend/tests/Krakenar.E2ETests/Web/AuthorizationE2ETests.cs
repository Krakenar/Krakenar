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
}
