using Krakenar.Client;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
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

  [Fact(DisplayName = "Realm user Basic credentials should return 401 Unauthorized.")]
  public async Task Given_RealmUserCredentials_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, settings);

    string uniqueName = $"basic_{Guid.NewGuid():N}";
    const string password = "P@s$W0rD";
    CreateOrReplaceUserResult created = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(created.Created);

    try
    {
      _ = await users.EnableAsync(created.User.Id, RequestOptions);
      _ = await users.ResetPasswordAsync(created.User.Id, new ResetUserPasswordPayload(password), RequestOptions);

      Credentials credentials = new(uniqueName, password);
      await AssertUnauthorizedAsync(credentials, realm: null);
      await AssertUnauthorizedAsync(credentials, Realm.UniqueSlug);
    }
    finally
    {
      _ = await users.DeleteAsync(created.User.Id, RequestOptions);
    }
  }

  private async Task AssertUnauthorizedAsync(Credentials credentials, string? realm)
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, credentials.Encode());
    if (!string.IsNullOrWhiteSpace(realm))
    {
      Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, realm));
    }

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.2", problemDetails.Type);
    Assert.Equal((int)HttpStatusCode.Unauthorized, problemDetails.Status);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("UserNotFound", problemDetails.Error.Code);
    Assert.Equal("The specified user was not found.", problemDetails.Detail);
  }
}
