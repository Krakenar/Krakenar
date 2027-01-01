using Krakenar.Client;
using Krakenar.Client.Sessions;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Users;
using Krakenar.Host.Models.Account;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class SessionE2ETests : E2ETests
{
  public SessionE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Session authentication should work correctly.")]
  public async Task Given_ValidCredentials_When_SignIn_Then_SessionAuthenticated()
  {
    Uri requestUri = new("/api/sign/in", UriKind.Relative);
    using HttpRequestMessage signInRequest = new(HttpMethod.Post, requestUri);
    Assert.NotNull(KrakenarSettings.Basic);
    SignInAccountPayload payload = new(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim());
    signInRequest.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage signInResponse = await HttpClient.SendAsync(signInRequest);
    signInResponse.EnsureSuccessStatusCode();
    CurrentUser? currentUser = await signInResponse.Content.ReadFromJsonAsync<CurrentUser>();
    Assert.NotNull(currentUser);

    Assert.True(signInResponse.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies));
    AssertCookieFlags(cookies);
    string session = cookies.Single(v => v.StartsWith(".AspNetCore.Session=", StringComparison.Ordinal)).Split(';')[0];

    requestUri = new($"/api/users/{currentUser.Id}", UriKind.Relative);
    using HttpRequestMessage readUserRequest = new(HttpMethod.Get, requestUri);
    readUserRequest.Headers.Add("Cookie", session);

    using HttpResponseMessage readUserResponse = await HttpClient.SendAsync(readUserRequest);
    readUserResponse.EnsureSuccessStatusCode();
    UserDto? user = await readUserResponse.Content.ReadFromJsonAsync<UserDto>(SerializerOptions);
    Assert.NotNull(user);

    Assert.Equal(currentUser.Id, user.Id);
    Assert.Equal(currentUser.DisplayName, user.FullName ?? user.UniqueName);
    Assert.Equal(currentUser.EmailAddress, user.Email?.Address);
    Assert.Equal(currentUser.PictureUrl, user.Picture);

    Assert.NotNull(user.AuthenticatedOn);
    Assert.Equal(DateTime.UtcNow, user.AuthenticatedOn.Value, TimeSpan.FromSeconds(10));
  }

  [Fact(DisplayName = "Session renewal middleware should work correctly.")]
  public async Task Given_RefreshToken_When_RenewSession_Then_SessionRenewed()
  {
    Uri requestUri = new("/api/sign/in", UriKind.Relative);
    using HttpRequestMessage signInRequest = new(HttpMethod.Post, requestUri);
    Assert.NotNull(KrakenarSettings.Basic);
    SignInAccountPayload payload = new(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim());
    signInRequest.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage signInResponse = await HttpClient.SendAsync(signInRequest);
    signInResponse.EnsureSuccessStatusCode();
    CurrentUser? currentUser = await signInResponse.Content.ReadFromJsonAsync<CurrentUser>();
    Assert.NotNull(currentUser);

    Assert.True(signInResponse.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies));
    string refreshToken = cookies.Single(v => v.StartsWith("refresh_token=", StringComparison.Ordinal)).Split(';')[0];

    requestUri = new($"/api/sessions/{currentUser.SessionId}", UriKind.Relative);
    using HttpRequestMessage readSessionRequest = new(HttpMethod.Get, requestUri);
    readSessionRequest.Headers.Add("Cookie", refreshToken);

    using HttpResponseMessage readSessionResponse = await HttpClient.SendAsync(readSessionRequest);
    readSessionResponse.EnsureSuccessStatusCode();
    SessionDto? session = await readSessionResponse.Content.ReadFromJsonAsync<SessionDto>(SerializerOptions);
    Assert.NotNull(session);
    Assert.Equal(currentUser.SessionId, session.Id);
    Assert.Equal(currentUser.Id, session.User.Id);
    Assert.True(session.IsPersistent);
    Assert.True(session.IsActive);
    Assert.Null(session.RefreshToken);
    Assert.NotEmpty(session.CustomAttributes);

    Assert.True(readSessionResponse.Headers.TryGetValues("Set-Cookie", out cookies));
    Assert.Contains(cookies, value => value.StartsWith(".AspNetCore.Session=", StringComparison.Ordinal));
    Assert.NotEqual(refreshToken, cookies.Single(value => value.StartsWith("refresh_token=", StringComparison.Ordinal)).Split(';')[0]);
  }

  [Fact(DisplayName = "Session authentication should be skipped when an Authorization header is present.")]
  public async Task Given_SessionCookieAndInvalidAuthorization_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    (_, string sessionCookie) = await SignInAdminAsync();

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Add("Cookie", sessionCookie);
    Assert.True(request.Headers.TryAddWithoutValidation("Authorization", "Basic !!!"));

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.True(string.IsNullOrWhiteSpace(content));
  }

  [Fact(DisplayName = "RenewSession should be skipped when an Authorization header is present.")]
  public async Task Given_AuthorizationHeader_When_RefreshTokenCookie_Then_SessionNotRenewed()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    string refreshToken = await SignInAndGetRefreshTokenAsync();

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    request.Headers.Add("Cookie", refreshToken);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    AssertRefreshTokenNotRenewed(response, refreshToken);
  }

  [Fact(DisplayName = "RenewSession should be skipped when a session already exists.")]
  public async Task Given_ExistingSession_When_RefreshTokenCookie_Then_SessionNotRenewed()
  {
    (string sessionCookie, string refreshToken) = await SignInAndGetCookiesAsync();

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Add("Cookie", $"{sessionCookie}; {refreshToken}");

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    AssertRefreshTokenNotRenewed(response, refreshToken);
  }

  [Fact(DisplayName = "Invalid refresh token cookie should be deleted by the renewal middleware.")]
  public async Task Given_InvalidRefreshTokenCookie_When_RenewSession_Then_CookieDeleted()
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Add("Cookie", $"refresh_token={new string('x', 69)}");

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.True(string.IsNullOrWhiteSpace(content));

    Assert.True(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies));
    string deleted = Assert.Single(cookies, value => value.StartsWith("refresh_token=", StringComparison.Ordinal));
    Assert.StartsWith("refresh_token=;", deleted);
    Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleted);
  }

  [Fact(DisplayName = "Missing session cookie should return 401 Unauthorized.")]
  public async Task Given_MissingSession_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    (UserDto user, _, string sessionCookie) = await CreatePlatformSessionAsync();
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, KrakenarSettings);

    try
    {
      _ = await users.DeleteAsync(user.Id, RequestOptions);
      await AssertSessionRejectedAsync(sessionCookie);
    }
    finally
    {
      _ = await TryDeleteUserAsync(users, user.Id);
    }
  }

  [Fact(DisplayName = "Ended session cookie should return 401 Unauthorized.")]
  public async Task Given_EndedSession_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    (CurrentUser currentUser, string sessionCookie) = await SignInAdminAsync();
    using HttpClient sessionHttpClient = new();
    SessionClient sessions = new(sessionHttpClient, KrakenarSettings);

    SessionDto session = await sessions.SignOutAsync(currentUser.SessionId, RequestOptions);
    Assert.False(session.IsActive);

    await AssertSessionRejectedAsync(sessionCookie);
  }

  [Fact(DisplayName = "Disabled user session cookie should return 401 Unauthorized.")]
  public async Task Given_DisabledUserSession_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    (UserDto user, _, string sessionCookie) = await CreatePlatformSessionAsync();
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, KrakenarSettings);

    try
    {
      UserDto disabled = await users.DisableAsync(user.Id, RequestOptions);
      Assert.True(disabled.IsDisabled);
      await AssertSessionRejectedAsync(sessionCookie);
    }
    finally
    {
      _ = await TryDeleteUserAsync(users, user.Id);
    }
  }

  private async Task<(UserDto User, CurrentUser CurrentUser, string SessionCookie)> CreatePlatformSessionAsync()
  {
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, KrakenarSettings);

    string uniqueName = $"session_{Guid.NewGuid():N}";
    CreateOrReplaceUserResult created = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(created.Created);

    _ = await users.ResetPasswordAsync(created.User.Id, new ResetUserPasswordPayload("P@s$W0rD"), RequestOptions);
    (CurrentUser currentUser, string sessionCookie) = await SignInAsync(uniqueName, "P@s$W0rD");
    return (created.User, currentUser, sessionCookie);
  }

  private async Task<(CurrentUser CurrentUser, string SessionCookie)> SignInAdminAsync()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    return await SignInAsync(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim());
  }

  private async Task<(CurrentUser CurrentUser, string SessionCookie)> SignInAsync(string username, string password)
  {
    Uri requestUri = new("/api/sign/in", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Content = JsonContent.Create(new SignInAccountPayload(username, password), mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    CurrentUser? currentUser = await response.Content.ReadFromJsonAsync<CurrentUser>();
    Assert.NotNull(currentUser);

    Assert.True(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies));
    string sessionCookie = cookies.Single(value => value.StartsWith(".AspNetCore.Session=", StringComparison.Ordinal)).Split(';')[0];
    return (currentUser, sessionCookie);
  }

  private async Task<string> SignInAndGetRefreshTokenAsync()
  {
    (_, string refreshToken) = await SignInAndGetCookiesAsync();
    return refreshToken;
  }

  private async Task<(string SessionCookie, string RefreshToken)> SignInAndGetCookiesAsync()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new("/api/sign/in", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Content = JsonContent.Create(
      new SignInAccountPayload(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim()),
      mediaType: null,
      SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.True(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies));
    string sessionCookie = cookies.Single(value => value.StartsWith(".AspNetCore.Session=", StringComparison.Ordinal)).Split(';')[0];
    string refreshToken = cookies.Single(value => value.StartsWith("refresh_token=", StringComparison.Ordinal)).Split(';')[0];
    return (sessionCookie, refreshToken);
  }

  private static void AssertCookieFlags(IEnumerable<string> cookies)
  {
    string refreshToken = Assert.Single(cookies, value => value.StartsWith("refresh_token=", StringComparison.Ordinal));
    Assert.Contains("httponly", refreshToken, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("samesite=strict", refreshToken, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("secure", refreshToken, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("max-age=604800", refreshToken, StringComparison.OrdinalIgnoreCase);

    string session = Assert.Single(cookies, value => value.StartsWith(".AspNetCore.Session=", StringComparison.Ordinal));
    Assert.Contains("httponly", session, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("samesite=strict", session, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("secure", session, StringComparison.OrdinalIgnoreCase);
  }

  private static void AssertRefreshTokenNotRenewed(HttpResponseMessage response, string refreshToken)
  {
    if (!response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies))
    {
      return;
    }

    string? renewed = cookies.SingleOrDefault(value => value.StartsWith("refresh_token=", StringComparison.Ordinal));
    if (renewed is not null)
    {
      Assert.Equal(refreshToken, renewed.Split(';')[0]);
    }
  }

  private async Task AssertSessionRejectedAsync(string sessionCookie)
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Add("Cookie", sessionCookie);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    Assert.True(string.IsNullOrWhiteSpace(content));

    Assert.True(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies));
    string deleted = Assert.Single(cookies, value => value.StartsWith("refresh_token=", StringComparison.Ordinal));
    Assert.StartsWith("refresh_token=;", deleted);
    Assert.Contains("expires=Thu, 01 Jan 1970 00:00:00 GMT", deleted);
  }

  private async Task<UserDto?> TryDeleteUserAsync(UserClient users, Guid id)
  {
    try
    {
      return await users.DeleteAsync(id, RequestOptions);
    }
    catch (KrakenarClientException)
    {
      return null;
    }
  }
}
