using Krakenar.Client;
using Krakenar.Client.ApiKeys;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ApiKeyE2ETests : E2ETests
{
  public ApiKeyE2ETests() : base()
  {
  }

  [Fact(DisplayName = "API Key authentication should work correctly.")]
  public async Task Given_ValidCredentials_When_SignIn_Then_ApiKeyAuthenticated()
  {
    using HttpClient httpClient = new();
    ApiKeyClient apiKeys = new(httpClient, KrakenarSettings);

    CreateOrReplaceApiKeyPayload payload = new("API Key Authentication Tests");
    CreateOrReplaceApiKeyResult apiKeyResult = await apiKeys.CreateOrReplaceAsync(payload, id: null, RequestOptions);
    Assert.True(apiKeyResult.Created);
    ApiKeyDto? apiKey = apiKeyResult.ApiKey;
    Assert.NotNull(apiKey);
    Assert.Null(apiKey.Realm);
    Assert.NotNull(apiKey.XApiKey);
    Guid apiKeyId = apiKey.Id;

    Uri requestUri = new($"/api/keys/{apiKeyId}", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, apiKey.XApiKey);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    apiKey = await response.Content.ReadFromJsonAsync<ApiKeyDto>(SerializerOptions);
    Assert.NotNull(apiKey);
    Assert.Equal(apiKeyId, apiKey.Id);

    apiKey = await apiKeys.DeleteAsync(apiKey.Id, RequestOptions);
    Assert.NotNull(apiKey);
    Assert.Equal(apiKeyId, apiKey.Id);
  }

  [Fact(DisplayName = "Expired API key should return 401 Unauthorized.")]
  public async Task Given_ExpiredApiKey_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    using HttpClient httpClient = new();
    ApiKeyClient apiKeys = new(httpClient, KrakenarSettings);

    CreateOrReplaceApiKeyResult created = await apiKeys.CreateOrReplaceAsync(new CreateOrReplaceApiKeyPayload("Expired API Key")
    {
      ExpiresOn = DateTime.UtcNow.AddMinutes(-1)
    }, id: null, RequestOptions);
    Assert.True(created.Created);
    Assert.NotNull(created.ApiKey.XApiKey);

    try
    {
      Uri requestUri = new("/api/configuration", UriKind.Relative);
      using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
      request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, created.ApiKey.XApiKey);

      using HttpResponseMessage response = await HttpClient.SendAsync(request);
      Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

      string content = await response.Content.ReadAsStringAsync();
      ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
      Assert.NotNull(problemDetails);
      Assert.Equal("ApiKeyIsExpired", problemDetails.Error?.Code);
      Assert.Equal("The specified API key is expired.", problemDetails.Detail);
    }
    finally
    {
      _ = await apiKeys.DeleteAsync(created.ApiKey.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "Realm API key should return 401 Unauthorized.")]
  public async Task Given_RealmApiKey_When_AuthorizeEndpoint_Then_Unauthorized()
  {
    await InitializeRealmAsync();

    KrakenarSettings realmSettings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient apiKeyHttpClient = new();
    ApiKeyClient apiKeys = new(apiKeyHttpClient, realmSettings);

    CreateOrReplaceApiKeyResult created = await apiKeys.CreateOrReplaceAsync(
      new CreateOrReplaceApiKeyPayload("Realm API Key Authentication"), id: null, RequestOptions);
    Assert.True(created.Created);
    Assert.NotNull(created.ApiKey.XApiKey);
    Assert.Equal(Realm.Id, created.ApiKey.Realm?.Id);

    try
    {
      await AssertUnauthorizedAsync(created.ApiKey.XApiKey, realm: null);
      await AssertUnauthorizedAsync(created.ApiKey.XApiKey, Realm.UniqueSlug);
    }
    finally
    {
      _ = await apiKeys.DeleteAsync(created.ApiKey.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "API Key authentication should impersonate the subject.")]
  public async Task Given_ApiKeyAndSubject_When_UpdateUser_Then_SubjectResolved()
  {
    await InitializeRealmAsync();

    using HttpClient apiKeyHttpClient = new();
    ApiKeyClient apiKeys = new(apiKeyHttpClient, KrakenarSettings);
    KrakenarSettings realmSettings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient userHttpClient = new();
    UserClient users = new(userHttpClient, realmSettings);

    CreateOrReplaceApiKeyResult createdKey = await apiKeys.CreateOrReplaceAsync(
      new CreateOrReplaceApiKeyPayload("Impersonation API Key"), id: null, RequestOptions);
    Assert.True(createdKey.Created);
    Assert.NotNull(createdKey.ApiKey.XApiKey);

    string uniqueName = $"apikey_subject_{Guid.NewGuid():N}";
    CreateOrReplaceUserResult createdUser = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(createdUser.Created);

    try
    {
      string firstName = $"Subject_{Guid.NewGuid():N}";
      UserDto updated = await users.UpdateAsync(createdUser.User.Id, new UpdateUserPayload
      {
        FirstName = new Optional<string>(firstName)
      }, new RequestOptions
      {
        ApiKey = createdKey.ApiKey.XApiKey,
        Realm = Realm.UniqueSlug,
        Subject = createdUser.User.Id.ToString()
      });

      Assert.Equal(firstName, updated.FirstName);
      Assert.Equal(createdUser.User.Id, updated.UpdatedBy.Id);
      Assert.Equal(Realm.Id, updated.UpdatedBy.RealmId);
    }
    finally
    {
      _ = await users.DeleteAsync(createdUser.User.Id, RequestOptions);
      _ = await apiKeys.DeleteAsync(createdKey.ApiKey.Id, RequestOptions);
    }
  }

  private async Task AssertUnauthorizedAsync(string xApiKey, string? realm)
  {
    Uri requestUri = new("/api/configuration", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Bearer, xApiKey);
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
    Assert.Equal("ApiKeyNotFound", problemDetails.Error.Code);
    Assert.Equal("The specified API key was not found.", problemDetails.Detail);
  }
}
