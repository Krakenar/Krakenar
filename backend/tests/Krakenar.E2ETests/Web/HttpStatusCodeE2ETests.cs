using Krakenar.Client;
using Krakenar.Client.Realms;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class HttpStatusCodeE2ETests : E2ETests
{
  public HttpStatusCodeE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Validation failures should return 400 Bad Request.")]
  public async Task Given_InvalidPayload_When_CreateUser_Then_BadRequest()
  {
    using HttpResponseMessage response = await SendAuthenticatedAsync(HttpMethod.Post, "/api/users", new CreateOrReplaceUserPayload("invalid!"));
    await AssertProblemDetailsAsync(response, HttpStatusCode.BadRequest, "Validation");
  }

  [Fact(DisplayName = "Authentication middleware should return 401 Unauthorized without credentials.")]
  public async Task Given_NoCredentials_When_ProtectedEndpoint_Then_Unauthorized()
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
  }

  [Fact(DisplayName = "Authentication middleware should return 401 Unauthorized for invalid credentials.")]
  public async Task Given_InvalidCredentials_When_ProtectedEndpoint_Then_Unauthorized()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    Credentials credentials = new(KrakenarSettings.Basic.Username.Trim(), "wrong");

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, credentials.Encode());

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    await AssertProblemDetailsAsync(response, HttpStatusCode.Unauthorized, "IncorrectUserPassword");
  }

  [Fact(DisplayName = "Authorization failures should return 403 Forbidden.")]
  public async Task Given_UnauthenticatedImpersonation_When_ReadPublishedContent_Then_Forbidden()
  {
    Uri requestUri = new($"/api/contents/{Guid.NewGuid()}/published", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    Assert.True(request.Headers.TryAddWithoutValidation(Headers.Subject, Guid.NewGuid().ToString()));

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    await AssertProblemDetailsAsync(response, HttpStatusCode.Forbidden, "PermissionDenied");
  }

  [Fact(DisplayName = "Missing resources should return 404 Not Found.")]
  public async Task Given_MissingUser_When_Read_Then_NotFound()
  {
    Guid id = Guid.Parse("00000000-0000-0000-0000-000000000099");
    using HttpResponseMessage response = await SendAuthenticatedAsync(HttpMethod.Get, $"/api/users/{id}");
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
  }

  [Fact(DisplayName = "Missing entities should return 404 Not Found.")]
  public async Task Given_MissingRealm_When_Delete_Then_NotFound()
  {
    Guid id = Guid.Parse("00000000-0000-0000-0000-000000000001");
    using HttpResponseMessage response = await SendAuthenticatedAsync(HttpMethod.Delete, $"/api/realms/{id}");
    await AssertProblemDetailsAsync(response, HttpStatusCode.NotFound, "EntityNotFound");
  }

  [Fact(DisplayName = "Conflicts should return 409 Conflict.")]
  public async Task Given_UniqueNameConflict_When_CreateUser_Then_Conflict()
  {
    using HttpResponseMessage response = await SendAuthenticatedAsync(HttpMethod.Post, "/api/users", new CreateOrReplaceUserPayload("admin"));
    await AssertProblemDetailsAsync(response, HttpStatusCode.Conflict, "UniqueNameAlreadyUsed");
  }

  [Fact(DisplayName = "Unexpected errors should return 500 Internal Server Error.")]
  public async Task Given_UnexpectedError_When_ReadDefaultLanguage_Then_InternalServerError()
  {
    using HttpClient realmClient = new();
    RealmClient realms = new(realmClient, KrakenarSettings);

    string uniqueSlug = $"status-codes-{Guid.NewGuid():N}";
    CreateOrReplaceRealmResult created = await realms.CreateOrReplaceAsync(new CreateOrReplaceRealmPayload(uniqueSlug), id: null, RequestOptions);
    Assert.True(created.Created);
    await RemoveRealmDefaultLanguageAsync(created.Realm.Id);

    try
    {
      using HttpResponseMessage response = await SendAuthenticatedAsync(HttpMethod.Get, "/api/languages/default", realm: uniqueSlug);
      Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

      string content = await response.Content.ReadAsStringAsync();
      ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
      Assert.NotNull(problemDetails);
      Assert.Equal((int)HttpStatusCode.InternalServerError, problemDetails.Status);
      Assert.NotNull(problemDetails.Error);
    }
    finally
    {
      _ = await realms.DeleteAsync(created.Realm.Id, RequestOptions);
    }
  }

  private async Task<HttpResponseMessage> SendAuthenticatedAsync(HttpMethod method, string path, object? payload = null, string? realm = null)
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(method, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    if (realm is not null)
    {
      Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, realm));
    }
    if (payload is not null)
    {
      request.Content = JsonContent.Create(payload, payload.GetType(), mediaType: null, SerializerOptions);
    }

    return await HttpClient.SendAsync(request);
  }

  private async Task AssertProblemDetailsAsync(HttpResponseMessage response, HttpStatusCode statusCode, string errorCode)
  {
    Assert.Equal(statusCode, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal((int)statusCode, problemDetails.Status);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal(errorCode, problemDetails.Error.Code);
  }
}
