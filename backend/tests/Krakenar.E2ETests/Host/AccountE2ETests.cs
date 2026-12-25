using Krakenar.Client;
using Krakenar.Host.Models.Account;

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
    Assert.Contains("Username", problemDetails.Detail);
    Assert.Contains("Password", problemDetails.Detail);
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
    GetTokenPayload payload = new("not-a-valid-refresh-token");
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", payload, HttpStatusCode.Unauthorized);
    AssertUnauthorized(problemDetails, "/api/auth/token", "InvalidRefreshToken", "Invalid Refresh Token", "The specified value is not a valid refresh token.");
  }

  [Fact(DisplayName = "GetToken should fail when neither credentials nor refresh token are specified.")]
  public async Task Given_EmptyPayload_When_GetToken_Then_BadRequest()
  {
    ProblemDetails problemDetails = await PostAsync("/api/auth/token", new GetTokenPayload(), HttpStatusCode.BadRequest);
    AssertValidation(problemDetails, "/api/auth/token");
    Assert.Contains("Exactly one of refresh token or credentials must be specified.", problemDetails.Detail);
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
    Assert.Contains("Exactly one of refresh token or credentials must be specified.", problemDetails.Detail);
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
    Assert.StartsWith("Validation failed", problemDetails.Detail);
  }
}
