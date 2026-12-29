using Krakenar.Client;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ResolveSubjectE2ETests : E2ETests
{
  public ResolveSubjectE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Invalid X-Subject header should return 400 Bad Request.")]
  public async Task Given_InvalidSubjectHeader_When_ReadConfiguration_Then_BadRequest()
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
    AssertValidationFailures(problemDetails.Error, "The subject header value is not valid.");
  }

  [Theory(DisplayName = "Overly long X-Subject header should return 400 Bad Request.")]
  [InlineData(256, 0)]
  [InlineData(256, 5)]
  [InlineData(3, 256)]
  public async Task Given_OverlyLongSubjectHeader_When_ReadConfiguration_Then_BadRequest(int keyLength, int valueLength)
  {
    string subject = valueLength == 0 ? new string('a', keyLength) : $"{new string('a', keyLength)}:{new string('b', valueLength)}";
    using HttpResponseMessage response = await SendAsync(subject);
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
    AssertValidationFailures(problemDetails.Error, "The subject header value is not valid.");
  }

  [Fact(DisplayName = "Multiple X-Subject headers should return 400 Bad Request.")]
  public async Task Given_MultipleSubjectHeaders_When_ReadConfiguration_Then_BadRequest()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    Assert.NotNull(HttpClient.BaseAddress);

    RawHttpResponse response = await RawHttp.GetAsync(HttpClient.BaseAddress, "/api/configuration",
    [
      new("Authorization", $"{Schemes.Basic} {KrakenarSettings.Basic.Encode()}"),
      new(Headers.Subject, "admin"),
      new(Headers.Subject, "other-user")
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
    AssertValidationFailures(problemDetails.Error, "At most one subject header value is expected, but multiple were specified.");
  }

  [Fact(DisplayName = "X-Subject custom identifier should resolve the subject.")]
  public async Task Given_CustomIdentifierSubject_When_UpdateUser_Then_SubjectResolved()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, settings);

    string uniqueName = $"subject_{Guid.NewGuid():N}";
    CreateOrReplaceUserResult created = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(created.Created);

    try
    {
      string key = "Google";
      string value = Guid.NewGuid().ToString("N");
      UserDto user = await users.SaveIdentifierAsync(created.User.Id, key, new SaveUserIdentifierPayload(value), RequestOptions);
      Assert.Equal(value, user.CustomIdentifiers[key]);

      string firstName = $"Subject_{Guid.NewGuid():N}";
      UserDto updated = await users.UpdateAsync(user.Id, new UpdateUserPayload
      {
        FirstName = new Optional<string>(firstName)
      }, new RequestOptions { Subject = $"{key}:{value}" });

      Assert.Equal(firstName, updated.FirstName);
      Assert.Equal(user.Id, updated.UpdatedBy.Id);
      Assert.Equal(Realm.Id, updated.UpdatedBy.RealmId);
    }
    finally
    {
      _ = await users.DeleteAsync(created.User.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "X-Subject unique name should resolve the subject.")]
  public async Task Given_UniqueNameSubject_When_UpdateUser_Then_SubjectResolved()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, settings);

    string uniqueName = $"subject_{Guid.NewGuid():N}";
    CreateOrReplaceUserResult created = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(created.Created);

    try
    {
      string firstName = $"Subject_{Guid.NewGuid():N}";
      UserDto updated = await users.UpdateAsync(created.User.Id, new UpdateUserPayload
      {
        FirstName = new Optional<string>(firstName)
      }, new RequestOptions { Subject = uniqueName });

      Assert.Equal(firstName, updated.FirstName);
      Assert.Equal(created.User.Id, updated.UpdatedBy.Id);
      Assert.Equal(Realm.Id, updated.UpdatedBy.RealmId);
    }
    finally
    {
      _ = await users.DeleteAsync(created.User.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "Realm user X-Subject should return 404 Not Found in the global scope.")]
  public async Task Given_RealmUserSubject_When_ReadConfigurationWithoutRealm_Then_NotFound()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, settings);

    string uniqueName = $"subject_{Guid.NewGuid():N}";
    CreateOrReplaceUserResult created = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(created.Created);

    try
    {
      using HttpResponseMessage response = await SendAsync(uniqueName);
      await AssertSubjectNotFoundAsync(response, uniqueName);
    }
    finally
    {
      _ = await users.DeleteAsync(created.User.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "Global user X-Subject should return 404 Not Found when X-Realm is specified.")]
  public async Task Given_GlobalUserSubjectAndRealmHeader_When_ReadConfiguration_Then_NotFound()
  {
    await InitializeRealmAsync();

    Assert.NotNull(KrakenarSettings.Basic);
    string subject = KrakenarSettings.Basic.Username.Trim();
    using HttpResponseMessage response = await SendAsync(subject, Realm.UniqueSlug);
    await AssertSubjectNotFoundAsync(response, subject);
  }

  [Fact(DisplayName = "Unknown X-Subject header should return 404 Not Found.")]
  public async Task Given_UnknownSubjectHeader_When_ReadConfiguration_Then_NotFound()
  {
    string subject = Guid.NewGuid().ToString();
    using HttpResponseMessage response = await SendAsync(subject);
    await AssertSubjectNotFoundAsync(response, subject);
  }

  [Fact(DisplayName = "X-Subject unique name at the maximum length should return 404 Not Found when the user is unknown.")]
  public async Task Given_UniqueNameSubjectAtMaximumLength_When_ReadConfiguration_Then_NotFound()
  {
    string subject = new('a', 255);
    using HttpResponseMessage response = await SendAsync(subject);
    await AssertSubjectNotFoundAsync(response, subject);
  }

  [Fact(DisplayName = "X-Subject custom identifier at the maximum key and value lengths should return 404 Not Found when the user is unknown.")]
  public async Task Given_CustomIdentifierSubjectAtMaximumLength_When_ReadConfiguration_Then_NotFound()
  {
    string subject = $"{new string('a', 255)}:{new string('b', 255)}";
    using HttpResponseMessage response = await SendAsync(subject);
    await AssertSubjectNotFoundAsync(response, subject);
  }

  private async Task AssertSubjectNotFoundAsync(HttpResponseMessage response, string subject)
  {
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
    Assert.Equal("User", GetDataString(problemDetails.Error, "EntityType"));
    Assert.Equal(subject, GetDataString(problemDetails.Error, "AttemptedValue"));
    Assert.Equal(Headers.Subject, GetDataString(problemDetails.Error, "PropertyName"));
  }

  private async Task<HttpResponseMessage> SendAsync(string subject, string? realm = null)
  {
    Assert.NotNull(KrakenarSettings.Basic);

    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
    Assert.True(request.Headers.TryAddWithoutValidation(Headers.Subject, subject));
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
