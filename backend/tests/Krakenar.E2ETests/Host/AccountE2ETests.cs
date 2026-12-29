using Krakenar.Client;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Krakenar.Host.Models.Account;
using Krakenar.Web.Models.Authentication;

namespace Krakenar.Host;

[Collection(nameof(AlternateHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class AccountE2ETests : E2ETests
{
  private readonly AlternateHostFixture _alternateHost;

  public AccountE2ETests(AlternateHostFixture alternateHost) : base()
  {
    _alternateHost = alternateHost;
  }

  [Fact(DisplayName = "Sign-in should fail when the password is incorrect.")]
  public async Task Given_WrongPassword_When_SignIn_Then_Unauthorized()
  {
    ProblemDetails problemDetails = await PostAsync("/api/sign/in", new SignInAccountPayload("admin", "wrong"), HttpStatusCode.Unauthorized);
    AssertUnauthorized(problemDetails, "/api/sign/in", "IncorrectUserPassword", "Incorrect User Password", "The specified password did not match the user.");
  }

  [Fact(DisplayName = "Sign-in should fail when the payload is invalid.")]
  public async Task Given_EmptyCredentials_When_SignIn_Then_BadRequest()
  {
    ProblemDetails problemDetails = await PostAsync("/api/sign/in", new SignInAccountPayload(string.Empty, string.Empty), HttpStatusCode.BadRequest);
    AssertValidation(problemDetails, "/api/sign/in");
    AssertValidationFailures(problemDetails.Error!, "Username", "Password");
  }

  [Fact(DisplayName = "Sign-in should fail when the username or password is too long.")]
  public async Task Given_OversizedCredentials_When_SignIn_Then_BadRequest()
  {
    ProblemDetails problemDetails = await PostAsync("/api/sign/in", new SignInAccountPayload(new string('a', 256), new string('b', 129)), HttpStatusCode.BadRequest);
    AssertValidation(problemDetails, "/api/sign/in");
    AssertValidationFailures(problemDetails.Error!, "Username", "Password");
  }

  [Fact(DisplayName = "GetToken should fail when the password is incorrect.")]
  public async Task Given_WrongPassword_When_GetToken_Then_Unauthorized()
  {
    GetTokenPayload payload = new(new SignInAccountPayload("admin", "wrong"));
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", payload, HttpStatusCode.Unauthorized);
    AssertUnauthorized(problemDetails, "/api/auth/token", "IncorrectUserPassword", "Incorrect User Password", "The specified password did not match the user.");
  }

  [Fact(DisplayName = "GetToken should fail when the refresh token is invalid.")]
  public async Task Given_InvalidRefreshToken_When_GetToken_Then_Unauthorized()
  {
    GetTokenPayload payload = new(new string('x', 69));
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", payload, HttpStatusCode.Unauthorized);
    AssertUnauthorized(problemDetails, "/api/auth/token", "InvalidRefreshToken", "Invalid Refresh Token", "The specified value is not a valid refresh token.");
  }

  [Fact(DisplayName = "GetToken should fail when the username or password is too long.")]
  public async Task Given_OversizedCredentials_When_GetToken_Then_BadRequest()
  {
    GetTokenPayload payload = new(new SignInAccountPayload(new string('a', 256), new string('b', 129)));
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", payload, HttpStatusCode.BadRequest);
    AssertValidation(problemDetails, "/api/auth/token");
    AssertValidationFailures(problemDetails.Error!, "Username", "Password");
  }

  [Fact(DisplayName = "GetToken should fail when the refresh token length is invalid.")]
  public async Task Given_RefreshTokenWrongLength_When_GetToken_Then_BadRequest()
  {
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", new GetTokenPayload(new string('x', 70)), HttpStatusCode.BadRequest);
    AssertValidation(problemDetails, "/api/auth/token");
    AssertValidationFailures(problemDetails.Error!, "RefreshToken");
  }

  [Fact(DisplayName = "GetToken should fail when neither credentials nor refresh token are specified.")]
  public async Task Given_EmptyPayload_When_GetToken_Then_BadRequest()
  {
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", new GetTokenPayload(), HttpStatusCode.BadRequest);
    AssertValidation(problemDetails, "/api/auth/token");
    AssertValidationFailures(problemDetails.Error!, "Exactly one of refresh token or credentials must be specified.");
  }

  [Fact(DisplayName = "GetToken should fail when both credentials and refresh token are specified.")]
  public async Task Given_CredentialsAndRefreshToken_When_GetToken_Then_BadRequest()
  {
    GetTokenPayload payload = new()
    {
      RefreshToken = "refresh-token",
      Credentials = new SignInAccountPayload("admin", "P@s$W0rD")
    };
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", payload, HttpStatusCode.BadRequest);
    AssertValidation(problemDetails, "/api/auth/token");
    AssertValidationFailures(problemDetails.Error!, "Exactly one of refresh token or credentials must be specified.");
  }

  [Fact(DisplayName = "Sign-in should return InvalidCredentials when ExposeErrorDetail is false.")]
  public async Task Given_WrongPassword_When_SignInWithoutErrorDetail_Then_InvalidCredentials()
  {
    ProblemDetails problemDetails = await PostAlternateAsync("/api/sign/in", new SignInAccountPayload("admin", "wrong"));
    AssertInvalidCredentials(problemDetails, "/api/sign/in");
  }

  [Fact(DisplayName = "GetToken should return InvalidCredentials when ExposeErrorDetail is false.")]
  public async Task Given_WrongPassword_When_GetTokenWithoutErrorDetail_Then_InvalidCredentials()
  {
    GetTokenPayload payload = new(new SignInAccountPayload("admin", "wrong"));
    ProblemDetails problemDetails = await PostAlternateAsync("/api/auth/token", payload);
    AssertInvalidCredentials(problemDetails, "/api/auth/token");
  }

  [Fact(DisplayName = "GetToken should return InvalidCredentials for an invalid refresh token when ExposeErrorDetail is false.")]
  public async Task Given_InvalidRefreshToken_When_GetTokenWithoutErrorDetail_Then_InvalidCredentials()
  {
    ProblemDetails problemDetails = await PostAlternateAsync("/api/auth/token", new GetTokenPayload(new string('x', 69)));
    AssertInvalidCredentials(problemDetails, "/api/auth/token");
  }

  [Fact(DisplayName = "Sign-in should fail when X-Realm is specified.")]
  public async Task Given_RealmHeader_When_SignIn_Then_BadRequest()
  {
    await InitializeRealmAsync();

    Assert.NotNull(KrakenarSettings.Basic);
    ProblemDetails problemDetails = await PostWithRealmAsync(
      "/api/sign/in",
      new SignInAccountPayload(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim()),
      HttpStatusCode.BadRequest);
    AssertRealmScopeRejected(problemDetails, "/api/sign/in");
  }

  [Fact(DisplayName = "GetToken should fail when X-Realm is specified.")]
  public async Task Given_RealmHeader_When_GetToken_Then_BadRequest()
  {
    await InitializeRealmAsync();

    Assert.NotNull(KrakenarSettings.Basic);
    ProblemDetails problemDetails = await PostWithRealmAsync(
      "/api/auth/token",
      new GetTokenPayload(new SignInAccountPayload(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim())),
      HttpStatusCode.BadRequest);
    AssertRealmScopeRejected(problemDetails, "/api/auth/token");
  }

  [Fact(DisplayName = "Realm user should not sign in or get a token when X-Realm is specified.")]
  public async Task Given_RealmUserAndRealmHeader_When_SignInAndGetToken_Then_BadRequest()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, settings);

    string uniqueName = $"account_{Guid.NewGuid():N}";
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

      ProblemDetails signInProblem = await PostWithRealmAsync("/api/sign/in", new SignInAccountPayload(uniqueName, password), HttpStatusCode.BadRequest);
      AssertRealmScopeRejected(signInProblem, "/api/sign/in");

      ProblemDetails getTokenProblem = await PostWithRealmAsync(
        "/api/auth/token",
        new GetTokenPayload(new SignInAccountPayload(uniqueName, password)),
        HttpStatusCode.BadRequest);
      AssertRealmScopeRejected(getTokenProblem, "/api/auth/token");
    }
    finally
    {
      _ = await users.DeleteAsync(created.User.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "Realm user should not sign in or get a token in the global scope.")]
  public async Task Given_RealmUser_When_SignInAndGetToken_Then_Unauthorized()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, settings);

    string uniqueName = $"account_{Guid.NewGuid():N}";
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

      ProblemDetails signInProblem = await PostAsync("/api/sign/in", new SignInAccountPayload(uniqueName, password), HttpStatusCode.Unauthorized);
      AssertUnauthorized(signInProblem, "/api/sign/in", "UserNotFound", "User Not Found", "The specified user was not found.");

      ProblemDetails getTokenProblem = await PostAsync(
        "/api/auth/token",
        new GetTokenPayload(new SignInAccountPayload(uniqueName, password)),
        HttpStatusCode.Unauthorized);
      AssertUnauthorized(getTokenProblem, "/api/auth/token", "UserNotFound", "User Not Found", "The specified user was not found.");
    }
    finally
    {
      _ = await users.DeleteAsync(created.User.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "GetToken should fail when refreshing a token with X-Realm specified.")]
  public async Task Given_RefreshTokenAndRealmHeader_When_GetToken_Then_BadRequest()
  {
    await InitializeRealmAsync();

    Assert.NotNull(KrakenarSettings.Basic);
    Uri requestUri = new("/api/auth/token", UriKind.Relative);
    using HttpRequestMessage getTokenRequest = new(HttpMethod.Post, requestUri);
    getTokenRequest.Content = JsonContent.Create(
      new GetTokenPayload(new SignInAccountPayload(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim())),
      mediaType: null,
      SerializerOptions);

    using HttpResponseMessage getTokenResponse = await HttpClient.SendAsync(getTokenRequest);
    getTokenResponse.EnsureSuccessStatusCode();
    TokenResponse? tokenResponse = await getTokenResponse.Content.ReadFromJsonAsync<TokenResponse>();
    Assert.NotNull(tokenResponse);
    Assert.NotNull(tokenResponse.RefreshToken);

    ProblemDetails problemDetails = await PostWithRealmAsync(
      "/api/auth/token",
      new GetTokenPayload(tokenResponse.RefreshToken),
      HttpStatusCode.BadRequest);
    AssertRealmScopeRejected(problemDetails, "/api/auth/token");
  }

  private async Task<ProblemDetails> PostAsync(string path, object payload, HttpStatusCode expectedStatusCode)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(expectedStatusCode, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal((int)expectedStatusCode, problemDetails.Status);
    Assert.EndsWith(path, problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    return problemDetails;
  }

  private async Task<ProblemDetails> PostWithRealmAsync(string path, object payload, HttpStatusCode expectedStatusCode)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, Realm.UniqueSlug));
    request.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(expectedStatusCode, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal((int)expectedStatusCode, problemDetails.Status);
    Assert.EndsWith(path, problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    return problemDetails;
  }

  private static void AssertRealmScopeRejected(ProblemDetails problemDetails, string path)
  {
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.EndsWith(path, problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    AssertValidationFailures(problemDetails.Error!, "Sign-in and token issuance require the global scope.");
  }

  private async Task<ProblemDetails> PostAlternateAsync(string path, object payload)
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    return problemDetails;
  }

  private static void AssertInvalidCredentials(ProblemDetails problemDetails, string path)
  {
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.2", problemDetails.Type);
    Assert.Equal("Invalid Credentials", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.Unauthorized, problemDetails.Status);
    Assert.Equal("The specified credentials are not valid.", problemDetails.Detail);
    Assert.EndsWith(path, problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("InvalidCredentials", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
  }

  private static void AssertUnauthorized(ProblemDetails problemDetails, string path, string exposedCode, string exposedTitle, string exposedDetail)
  {
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.2", problemDetails.Type);
    Assert.EndsWith(path, problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);

    if (problemDetails.Error.Code == exposedCode)
    {
      Assert.Equal(exposedTitle, problemDetails.Title);
      Assert.Equal(exposedDetail, problemDetails.Detail);
    }
    else
    {
      Assert.Equal("InvalidCredentials", problemDetails.Error.Code);
      Assert.Equal("Invalid Credentials", problemDetails.Title);
      Assert.Equal("The specified credentials are not valid.", problemDetails.Detail);
    }
  }

  private static void AssertValidation(ProblemDetails problemDetails, string path)
  {
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.EndsWith(path, problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    Assert.Equal("Validation failed.", problemDetails.Detail);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    Assert.True(problemDetails.Error.Data.ContainsKey("Failures"));
  }
}
