using Krakenar.Contracts;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class BasicE2ETests : E2ETests
{
  public BasicE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Basic authentication should work correctly.")]
  public async Task Given_ValidCredentials_When_SignIn_Then_BasicAuthenticated()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    string username = KrakenarSettings.Basic.Username.Trim();

    Uri requestUri = new($"/api/users/name:{username}", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    UserDto? user = await response.Content.ReadFromJsonAsync<UserDto>(SerializerOptions);
    Assert.NotNull(user);
    Assert.Equal(username, user.UniqueName);
    Assert.True(user.HasPassword);
    Assert.NotNull(user.AuthenticatedOn);
    Assert.Equal(DateTime.UtcNow, user.AuthenticatedOn.Value, TimeSpan.FromSeconds(10));
  }
}
