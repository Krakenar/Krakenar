using Krakenar.Client;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ResolveRealmE2ETests : E2ETests
{
  public ResolveRealmE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Invalid X-Realm header should return 400 Bad Request.")]
  public async Task Given_InvalidRealmHeader_When_ReadConfiguration_Then_BadRequest()
  {
    using HttpResponseMessage response = await SendAsync("   ");
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(response);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);
    Assert.Equal("Validation failed.", problemDetails.Detail);

    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    AssertValidationFailures(problemDetails.Error, "The realm header value is not valid.");
  }

  [Fact(DisplayName = "Overly long X-Realm header should return 400 Bad Request.")]
  public async Task Given_OverlyLongRealmHeader_When_ReadConfiguration_Then_BadRequest()
  {
    using HttpResponseMessage response = await SendAsync(new string('a', 256));
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(response);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);
    Assert.Equal("Validation failed.", problemDetails.Detail);

    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    AssertValidationFailures(problemDetails.Error, "The realm header value is not valid.");
  }

  [Fact(DisplayName = "Multiple X-Realm headers should return 400 Bad Request.")]
  public async Task Given_MultipleRealmHeaders_When_ReadConfiguration_Then_BadRequest()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    Assert.NotNull(HttpClient.BaseAddress);

    RawHttpResponse response = await RawHttp.GetAsync(HttpClient.BaseAddress, "/api/configuration",
    [
      new("Authorization", $"{Schemes.Basic} {KrakenarSettings.Basic.Encode()}"),
      new(Headers.Realm, "e2e-tests"),
      new(Headers.Realm, "other-realm")
    ]);
    Assert.Equal((int)HttpStatusCode.BadRequest, response.StatusCode);

    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(response.Body, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.1", problemDetails.Type);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.BadRequest, problemDetails.Status);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);
    Assert.Equal("Validation failed.", problemDetails.Detail);

    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    AssertValidationFailures(problemDetails.Error, "At most one realm header value is expected, but multiple were specified.");
  }

  [Fact(DisplayName = "X-Realm GUID should resolve the realm.")]
  public async Task Given_RealmIdHeader_When_ReadUser_Then_RealmResolved()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, settings);

    string uniqueName = $"realm_id_{Guid.NewGuid():N}";
    CreateOrReplaceUserResult created = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(created.Created);

    try
    {
      using HttpResponseMessage missingRealm = await SendUserAsync(created.User.Id, realm: null);
      Assert.Equal(HttpStatusCode.NotFound, missingRealm.StatusCode);

      using HttpResponseMessage response = await SendUserAsync(created.User.Id, Realm.Id.ToString());
      response.EnsureSuccessStatusCode();
      UserDto? user = await response.Content.ReadFromJsonAsync<UserDto>(SerializerOptions);
      Assert.NotNull(user);
      Assert.Equal(created.User.Id, user.Id);
      Assert.Equal(Realm.Id, user.Realm?.Id);
    }
    finally
    {
      _ = await users.DeleteAsync(created.User.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "X-Realm header at the slug maximum length should return 404 Not Found when the realm is unknown.")]
  public async Task Given_RealmHeaderAtMaximumLength_When_ReadConfiguration_Then_NotFound()
  {
    string realm = new('a', 255);
    using HttpResponseMessage response = await SendAsync(realm);
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(response);
    Assert.Equal("EntityNotFound", problemDetails.Error?.Code);
    Assert.Equal(realm, GetDataString(problemDetails.Error!, "AttemptedValue"));
  }

  [Fact(DisplayName = "Unknown X-Realm header should return 404 Not Found.")]
  public async Task Given_UnknownRealmHeader_When_ReadConfiguration_Then_NotFound()
  {
    string realm = $"missing-realm-{Guid.NewGuid():N}";
    using HttpResponseMessage response = await SendAsync(realm);
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(response);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problemDetails.Type);
    Assert.Equal("Entity Not Found", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.NotFound, problemDetails.Status);
    Assert.Equal("The specified entity was not found.", problemDetails.Detail);
    Assert.EndsWith("/api/configuration", problemDetails.Instance);

    Assert.NotNull(problemDetails.Error);
    Assert.Equal("EntityNotFound", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    Assert.Equal("Realm", GetDataString(problemDetails.Error, "EntityType"));
    Assert.Equal(realm, GetDataString(problemDetails.Error, "AttemptedValue"));
    Assert.Equal(Headers.Realm, GetDataString(problemDetails.Error, "PropertyName"));
  }

  private async Task<HttpResponseMessage> SendAsync(string realm)
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, realm));
    return await HttpClient.SendAsync(request);
  }

  private async Task<HttpResponseMessage> SendUserAsync(Guid id, string? realm)
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new($"/api/users/{id}", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    if (!string.IsNullOrWhiteSpace(realm))
    {
      Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, realm));
    }
    return await HttpClient.SendAsync(request);
  }

  private async Task<ProblemDetails> ReadProblemDetailsAsync(HttpResponseMessage response)
  {
    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    return problemDetails;
  }

  private static string? GetDataString(ErrorDto error, string key)
  {
    if (!error.Data.TryGetValue(key, out object? value) || value is null)
    {
      return null;
    }
    if (value is JsonElement element)
    {
      return element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
    }
    return value.ToString();
  }
}
