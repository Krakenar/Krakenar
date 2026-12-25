using Krakenar.Client;
using Krakenar.Client.ApiKeys;
using Krakenar.Client.Configuration;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Krakenar.Host.Models.Account;
using Krakenar.Web.Models.Authentication;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class RequestOptionsE2ETests : E2ETests
{
  public RequestOptionsE2ETests() : base()
  {
  }

  [Fact(DisplayName = "RequestOptions.ApiKey should authenticate the request.")]
  public async Task Given_ApiKey_When_ReadConfiguration_Then_Authenticated()
  {
    using HttpClient apiKeyHttpClient = new();
    ApiKeyClient apiKeys = new(apiKeyHttpClient, KrakenarSettings);

    CreateOrReplaceApiKeyResult created = await apiKeys.CreateOrReplaceAsync(new CreateOrReplaceApiKeyPayload("Request Options API Key"), id: null, RequestOptions);
    Assert.True(created.Created);
    Assert.NotNull(created.ApiKey.XApiKey);

    try
    {
      using HttpClient httpClient = new();
      ConfigurationClient configuration = new(httpClient, WithoutAuthentication());
      ConfigurationDto result = await configuration.ReadAsync(new RequestOptions { ApiKey = created.ApiKey.XApiKey });
      AssertConfiguration(result);
    }
    finally
    {
      _ = await apiKeys.DeleteAsync(created.ApiKey.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "RequestOptions.Basic should authenticate the request.")]
  public async Task Given_Basic_When_ReadConfiguration_Then_Authenticated()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    using HttpClient httpClient = new();
    ConfigurationClient configuration = new(httpClient, WithoutAuthentication());
    ConfigurationDto result = await configuration.ReadAsync(new RequestOptions { Basic = KrakenarSettings.Basic });
    AssertConfiguration(result);
  }

  [Fact(DisplayName = "RequestOptions.Bearer should authenticate the request.")]
  public async Task Given_Bearer_When_ReadConfiguration_Then_Authenticated()
  {
    string accessToken = await GetAccessTokenAsync();

    using HttpClient httpClient = new();
    ConfigurationClient configuration = new(httpClient, WithoutAuthentication());
    ConfigurationDto result = await configuration.ReadAsync(new RequestOptions { Bearer = accessToken });
    AssertConfiguration(result);
  }

  [Fact(DisplayName = "RequestOptions.Realm should resolve the realm.")]
  public async Task Given_Realm_When_ReadUser_Then_RealmResolved()
  {
    await InitializeRealmAsync();
    UserDto user = await CreateRealmUserAsync();

    try
    {
      using HttpClient httpClient = new();
      UserClient users = new(httpClient, KrakenarSettings);

      Assert.Null(await users.ReadAsync(user.Id, uniqueName: null, customIdentifier: null, RequestOptions));

      UserDto? found = await users.ReadAsync(user.Id, uniqueName: null, customIdentifier: null, new RequestOptions { Realm = Realm.UniqueSlug });
      Assert.NotNull(found);
      Assert.Equal(user.Id, found.Id);
      Assert.Equal(Realm.Id, found.Realm?.Id);
    }
    finally
    {
      await DeleteRealmUserAsync(user.Id);
    }
  }

  [Fact(DisplayName = "RequestOptions.Subject should resolve the subject.")]
  public async Task Given_Subject_When_UpdateUser_Then_SubjectResolved()
  {
    await InitializeRealmAsync();
    UserDto user = await CreateRealmUserAsync();

    try
    {
      KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug, Subject = null };
      using HttpClient httpClient = new();
      UserClient users = new(httpClient, settings);

      string firstName = $"Subject_{Guid.NewGuid():N}";
      UserDto updated = await users.UpdateAsync(user.Id, new UpdateUserPayload
      {
        FirstName = new Optional<string>(firstName)
      }, new RequestOptions { Subject = user.Id.ToString() });

      Assert.Equal(firstName, updated.FirstName);
      Assert.Equal(user.Id, updated.UpdatedBy.Id);
      Assert.Equal(Realm.Id, updated.UpdatedBy.RealmId);
    }
    finally
    {
      await DeleteRealmUserAsync(user.Id);
    }
  }

  [Fact(DisplayName = "RequestOptions.CancellationToken should cancel the request.")]
  public async Task Given_CancelledToken_When_ReadConfiguration_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    await cts.CancelAsync();

    using HttpClient httpClient = new();
    ConfigurationClient configuration = new(httpClient, KrakenarSettings);

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
      () => configuration.ReadAsync(new RequestOptions(cts.Token)));
  }

  private KrakenarSettings WithoutAuthentication() => KrakenarSettings with
  {
    ApiKey = null,
    Basic = null,
    Bearer = null,
    Realm = null,
    Subject = null
  };

  private async Task<UserDto> CreateRealmUserAsync()
  {
    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, settings);

    string uniqueName = $"request_options_{Guid.NewGuid():N}";
    CreateOrReplaceUserResult result = await users.CreateOrReplaceAsync(new CreateOrReplaceUserPayload(uniqueName)
    {
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, id: null, RequestOptions);
    Assert.True(result.Created);
    return result.User;
  }

  private async Task DeleteRealmUserAsync(Guid id)
  {
    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, settings);
    _ = await users.DeleteAsync(id, RequestOptions);
  }

  private async Task<string> GetAccessTokenAsync()
  {
    Assert.NotNull(KrakenarSettings.Basic);
    Uri requestUri = new("/api/auth/token", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    GetTokenPayload payload = new(new SignInAccountPayload(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim()));
    request.Content = JsonContent.Create(payload, mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    TokenResponse? token = await response.Content.ReadFromJsonAsync<TokenResponse>();
    Assert.NotNull(token);
    Assert.NotEmpty(token.AccessToken);
    return token.AccessToken;
  }

  private static void AssertConfiguration(ConfigurationDto configuration)
  {
    Assert.False(string.IsNullOrWhiteSpace(configuration.UniqueNameSettings.AllowedCharacters));
    Assert.True(configuration.PasswordSettings.RequiredLength > 0);
  }
}
