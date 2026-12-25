using Krakenar.Client.Tokens;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Tokens;
using Krakenar.Contracts.Users;
using Krakenar.Host.Models.Account;
using Krakenar.Web.Models.Authentication;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class BearerE2ETests : E2ETests
{
  public BearerE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Bearer authentication should work correctly.")]
  public async Task Given_ValidCredentials_When_SignIn_Then_BearerAuthenticated()
  {
    Uri requestUri = new("/api/auth/token", UriKind.Relative);
    using HttpRequestMessage getTokenRequest = new(HttpMethod.Post, requestUri);
    Assert.NotNull(KrakenarSettings.Basic);
    SignInAccountPayload credentials = new(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim());
    GetTokenPayload payload = new(credentials);
    getTokenRequest.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage getTokenResponse = await HttpClient.SendAsync(getTokenRequest);
    getTokenResponse.EnsureSuccessStatusCode();
    TokenResponse? tokenResponse = await getTokenResponse.Content.ReadFromJsonAsync<TokenResponse>();
    Assert.NotNull(tokenResponse);
    Assert.Equal(Schemes.Bearer, tokenResponse.TokenType);
    Assert.NotEmpty(tokenResponse.AccessToken);
    Assert.True(tokenResponse.ExpiresIn > 0);
    Assert.NotNull(tokenResponse.RefreshToken);
    Assert.Null(tokenResponse.Scope);

    requestUri = new($"/api/users/name:{credentials.Username}", UriKind.Relative);
    using HttpRequestMessage readUserRequest = new(HttpMethod.Get, requestUri);
    readUserRequest.Headers.Authorization = new AuthenticationHeaderValue(tokenResponse.TokenType, tokenResponse.AccessToken);

    using HttpResponseMessage readUserResponse = await HttpClient.SendAsync(readUserRequest);
    readUserResponse.EnsureSuccessStatusCode();
    UserDto? user = await readUserResponse.Content.ReadFromJsonAsync<UserDto>(SerializerOptions);
    Assert.NotNull(user);
    Assert.Equal(credentials.Username, user.UniqueName);
    Assert.True(user.HasPassword);

    Assert.NotNull(user.AuthenticatedOn);
    Assert.Equal(DateTime.UtcNow, user.AuthenticatedOn.Value, TimeSpan.FromSeconds(10));

    requestUri = new("/api/auth/token", UriKind.Relative);
    payload = new GetTokenPayload(tokenResponse.RefreshToken);
    using HttpRequestMessage refreshTokenRequest = new(HttpMethod.Post, requestUri);
    refreshTokenRequest.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage refreshTokenResponse = await HttpClient.SendAsync(refreshTokenRequest);
    refreshTokenResponse.EnsureSuccessStatusCode();
    tokenResponse = await refreshTokenResponse.Content.ReadFromJsonAsync<TokenResponse>();
    Assert.NotNull(tokenResponse);
    Assert.Equal(Schemes.Bearer, tokenResponse.TokenType);
    Assert.NotEmpty(tokenResponse.AccessToken);
    Assert.True(tokenResponse.ExpiresIn > 0);
    Assert.NotNull(tokenResponse.RefreshToken);
    Assert.Null(tokenResponse.Scope);
  }

  [Fact(DisplayName = "Bearer token created without a session claim should authenticate.")]
  public async Task Given_TokenWithoutSession_When_AuthorizeEndpoint_Then_BearerAuthenticated()
  {
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, KrakenarSettings);
    using HttpClient tokenHttpClient = new();
    TokenClient tokens = new(tokenHttpClient, KrakenarSettings);

    Assert.NotNull(KrakenarSettings.Basic);
    UserDto? admin = await users.ReadAsync(id: null, KrakenarSettings.Basic.Username.Trim(), customIdentifier: null, RequestOptions);
    Assert.NotNull(admin);

    CreatedToken createdToken = await tokens.CreateAsync(new CreateTokenPayload
    {
      Type = "at+jwt",
      Subject = admin.Id.ToString(),
      LifetimeSeconds = 60
    }, RequestOptions);
    Assert.NotEmpty(createdToken.Token);

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, createdToken.Token);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    ConfigurationDto? configuration = await response.Content.ReadFromJsonAsync<ConfigurationDto>(SerializerOptions);
    Assert.NotNull(configuration);
  }
}
