using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Encryption;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.ApiKeys;

[Trait(Traits.Category, Categories.Integration)]
public class ApiKeyIntegrationTests : IntegrationTests
{
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IApiKeyService _apiKeyService;
  private readonly KrakenarContext _database;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IPasswordManager _passwordManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly IRoleRepository _roleRepository;
  private readonly ITokenManager _tokenManager;

  private Role _role = null!;
  private ApiKey _apiKey = null!;

  public ApiKeyIntegrationTests()
  {
    _apiKeyRepository = ServiceProvider.GetRequiredService<IApiKeyRepository>();
    _apiKeyService = ServiceProvider.GetRequiredService<IApiKeyService>();
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _passwordManager = ServiceProvider.GetRequiredService<IPasswordManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _roleRepository = ServiceProvider.GetRequiredService<IRoleRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _role = new RoleBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName("reader")
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _roleRepository.SaveAsync(_role);

    _apiKey = CreateApiKey("Integration key");
    await _apiKeyRepository.SaveAsync(_apiKey);
  }

  [Fact(DisplayName = "It should create a new API key.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceApiKeyPayload payload = new()
    {
      DisplayName = " Service key ",
      Description = "  Used by the worker.  ",
      ExpiresOn = Context.Timestamp.AddDays(30),
      CustomAttributes = { ["scope"] = "worker" }
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceApiKeyResult result = await _apiKeyService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    ApiKeyDto apiKey = result.ApiKey;
    Assert.Equal(id, apiKey.Id);
    Assert.Equal("Service key", apiKey.DisplayName);
    Assert.Equal("Used by the worker.", apiKey.Description);
    Assert.NotNull(apiKey.ExpiresOn);
    Assert.False(string.IsNullOrWhiteSpace(apiKey.XApiKey));
    Assert.Equal("worker", apiKey.CustomAttributes["scope"]);
    Assert.NotNull(apiKey.Realm);
    Assert.Equal(Context.Realm!.Id.ToGuid(), apiKey.Realm.Id);

    XApiKey decoded = XApiKey.Decode(apiKey.XApiKey!);
    Assert.Equal(id, decoded.ApiKeyId);

    ApiKey? persisted = await _apiKeyRepository.LoadAsync(new ApiKeyId(Context.RealmId, id));
    Assert.NotNull(persisted);
    Assert.True(_passwordManager.Verify(decoded.Secret, persisted.SecretHash));
  }

  [Fact(DisplayName = "It should replace an existing API key.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceApiKeyPayload payload = new()
    {
      DisplayName = "Renamed key",
      Description = "Updated description",
      CustomAttributes = { ["scope"] = "cli" }
    };

    CreateOrReplaceApiKeyResult result = await _apiKeyService.CreateOrReplaceAsync(payload, _apiKey.EntityId);
    Assert.False(result.Created);
    Assert.Null(result.ApiKey.XApiKey);
    Assert.Equal("Renamed key", result.ApiKey.DisplayName);
    Assert.Equal("Updated description", result.ApiKey.Description);

    ApiKey? persisted = await _apiKeyRepository.LoadAsync(_apiKey.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Renamed key", persisted.DisplayName.Value);
    Assert.Equal(_apiKey.SecretHash, persisted.SecretHash);
  }

  [Fact(DisplayName = "It should update an existing API key.")]
  public async Task Given_ApiKey_When_Update_Then_Updated()
  {
    UpdateApiKeyPayload payload = new()
    {
      DisplayName = "Updated key",
      Description = new Optional<string>("  Updated description.  "),
      ExpiresOn = new Optional<DateTime?>(Context.Timestamp.AddDays(7)),
      CustomAttributes = new() { ["scope"] = "api" }
    };

    ApiKeyDto apiKey = await _apiKeyService.UpdateAsync(_apiKey.EntityId, payload);
    Assert.Equal("Updated key", apiKey.DisplayName);
    Assert.Equal("Updated description.", apiKey.Description);
    Assert.NotNull(apiKey.ExpiresOn);
    Assert.Null(apiKey.XApiKey);

    ApiKey? persisted = await _apiKeyRepository.LoadAsync(_apiKey.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Updated key", persisted.DisplayName.Value);
  }

  [Fact(DisplayName = "It should delete the API key and its role assignments.")]
  public async Task Given_AssignedApiKey_When_Delete_Then_Deleted()
  {
    _apiKey.Assign(_role, Context.Timestamp, Context.Party);
    await _apiKeyRepository.SaveAsync(_apiKey);

    ApiKeyDto deleted = await _apiKeyService.DeleteAsync(_apiKey.EntityId);
    Assert.Equal(_apiKey.EntityId, deleted.Id);
    Assert.Null(deleted.XApiKey);

    Assert.Null(await _apiKeyService.ReadAsync(_apiKey.EntityId));
    Assert.Empty(await _apiKeyRepository.LoadAsync(_role.Id));
  }

  [Fact(DisplayName = "It should authenticate an API key.")]
  public async Task Given_CreatedApiKey_When_Authenticate_Then_Authenticated()
  {
    CreateOrReplaceApiKeyResult created = await _apiKeyService.CreateOrReplaceAsync(new CreateOrReplaceApiKeyPayload("Auth key"));
    Assert.NotNull(created.ApiKey.XApiKey);

    ApiKeyDto authenticated = await _apiKeyService.AuthenticateAsync(new AuthenticateApiKeyPayload(created.ApiKey.XApiKey!));
    Assert.Equal(created.ApiKey.Id, authenticated.Id);
    Assert.NotNull(authenticated.AuthenticatedOn);
    Assert.Null(authenticated.XApiKey);

    ApiKeyEntity persisted = await _database.ApiKeys.AsNoTracking().SingleAsync(x => x.Id == created.ApiKey.Id);
    Assert.NotNull(persisted.AuthenticatedOn);
    Assert.Equal(authenticated.AuthenticatedOn.Value, persisted.AuthenticatedOn.Value, TimeSpan.FromSeconds(10));
  }

  [Fact(DisplayName = "It should throw InvalidXApiKeyException when the API key prefix is missing.")]
  public async Task Given_MissingPrefix_When_Authenticate_Then_InvalidXApiKeyException()
  {
    await Assert.ThrowsAsync<InvalidXApiKeyException>(
      () => _apiKeyService.AuthenticateAsync(new AuthenticateApiKeyPayload(new string('x', XApiKey.EncodedLength))));
  }

  [Fact(DisplayName = "It should throw ApiKeyNotFoundException when authenticating an API key from another realm.")]
  public async Task Given_OtherRealmApiKey_When_Authenticate_Then_ApiKeyNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other-auth");
    CreateOrReplaceApiKeyResult created;
    Realm original = Context.Realm!;
    await UseRealmAsync(otherRealm);
    created = await _apiKeyService.CreateOrReplaceAsync(new CreateOrReplaceApiKeyPayload("Foreign auth key"));
    await UseRealmAsync(original);

    Assert.NotNull(created.ApiKey.XApiKey);
    await Assert.ThrowsAsync<ApiKeyNotFoundException>(
      () => _apiKeyService.AuthenticateAsync(new AuthenticateApiKeyPayload(created.ApiKey.XApiKey!)));
  }

  [Fact(DisplayName = "It should throw IncorrectApiKeySecretException when the secret is wrong.")]
  public async Task Given_WrongSecret_When_Authenticate_Then_IncorrectApiKeySecretException()
  {
    CreateOrReplaceApiKeyResult created = await _apiKeyService.CreateOrReplaceAsync(new CreateOrReplaceApiKeyPayload("Auth key"));
    XApiKey decoded = XApiKey.Decode(created.ApiKey.XApiKey!);
    _passwordManager.GenerateBase64(XApiKey.SecretLength, out string otherSecret);
    string wrong = new XApiKey(decoded.ApiKeyId, otherSecret).ToString();

    IncorrectApiKeySecretException exception = await Assert.ThrowsAsync<IncorrectApiKeySecretException>(
      () => _apiKeyService.AuthenticateAsync(new AuthenticateApiKeyPayload(wrong)));
    Assert.Equal(created.ApiKey.Id, exception.Data["ApiKeyId"]);
  }

  [Fact(DisplayName = "It should throw ApiKeyIsExpiredException when the API key is expired.")]
  public async Task Given_ExpiredApiKey_When_Authenticate_Then_ApiKeyIsExpiredException()
  {
    CreateOrReplaceApiKeyResult created = await _apiKeyService.CreateOrReplaceAsync(new CreateOrReplaceApiKeyPayload("Expired key")
    {
      ExpiresOn = Context.Timestamp.AddSeconds(-1)
    });

    ApiKeyIsExpiredException exception = await Assert.ThrowsAsync<ApiKeyIsExpiredException>(
      () => _apiKeyService.AuthenticateAsync(new AuthenticateApiKeyPayload(created.ApiKey.XApiKey!)));
    Assert.Equal(created.ApiKey.Id, exception.Data["ApiKeyId"]);
  }

  [Fact(DisplayName = "It should assign and unassign a role.")]
  public async Task Given_Role_When_AssignAndUnassign_Then_Persisted()
  {
    ApiKeyDto assigned = await _apiKeyService.AssignRoleAsync(_apiKey.EntityId, _role.UniqueName.Value);
    Assert.Contains(assigned.Roles, role => role.Id == _role.EntityId);

    ApiKey? persisted = await _apiKeyRepository.LoadAsync(_apiKey.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.HasRole(_role));

    ApiKeyDto unassigned = await _apiKeyService.UnassignRoleAsync(_apiKey.EntityId, _role.EntityId.ToString());
    Assert.DoesNotContain(unassigned.Roles, role => role.Id == _role.EntityId);

    persisted = await _apiKeyRepository.LoadAsync(_apiKey.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.HasRole(_role));
  }

  [Fact(DisplayName = "It should return the API key found by identifier.")]
  public async Task Given_ApiKey_When_Read_Then_Returned()
  {
    ApiKeyDto? apiKey = await _apiKeyService.ReadAsync(_apiKey.EntityId);
    Assert.NotNull(apiKey);
    Assert.Equal(_apiKey.EntityId, apiKey.Id);
    Assert.Equal(_apiKey.DisplayName.Value, apiKey.DisplayName);
    Assert.Null(apiKey.XApiKey);
  }

  [Fact(DisplayName = "It should return null when the API key was not found.")]
  public async Task Given_Unknown_When_Read_Then_NullReturned()
  {
    Assert.Null(await _apiKeyService.ReadAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_ApiKeys_When_Search_Then_CorrectResults()
  {
    ApiKey alpha = CreateApiKey("Alpha key");
    ApiKey beta = CreateApiKey("Beta key");
    alpha.Assign(_role, Context.Timestamp, Context.Party);
    await _apiKeyRepository.SaveAsync([alpha, beta]);

    SearchResults<ApiKeyDto> results = await _apiKeyService.SearchAsync(new SearchApiKeysPayload
    {
      Ids = [_apiKey.EntityId, alpha.EntityId, beta.EntityId],
      RoleId = _role.EntityId,
      HasAuthenticated = false,
      Search = new TextSearch(["Alpha"], SearchMode.All),
      Sort = [new SortOption<ApiKeySort>(ApiKeySort.DisplayName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 1
    });
    Assert.Equal(1, results.Total);
    Assert.Equal(alpha.EntityId, Assert.Single(results.Items).Id);

    SearchResults<ApiKeyDto> page = await _apiKeyService.SearchAsync(new SearchApiKeysPayload
    {
      Ids = [_apiKey.EntityId, alpha.EntityId, beta.EntityId],
      Sort = [new SortOption<ApiKeySort>(ApiKeySort.DisplayName, SortDirection.Ascending)],
      Offset = 1,
      Limit = 1
    });
    Assert.Equal(3, page.Total);
    Assert.Equal(beta.EntityId, Assert.Single(page.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no API key matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<ApiKeyDto> results = await _apiKeyService.SearchAsync(new SearchApiKeysPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should not return an API key from another realm.")]
  public async Task Given_OtherRealmApiKey_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    ApiKey foreign = await SaveApiKeyInRealmAsync(otherRealm, "Foreign key");

    Assert.Null(await _apiKeyService.ReadAsync(foreign.EntityId));

    SearchResults<ApiKeyDto> results = await _apiKeyService.SearchAsync(new SearchApiKeysPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating an API key from another realm.")]
  public async Task Given_OtherRealmApiKey_When_Update_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    ApiKey foreign = await SaveApiKeyInRealmAsync(otherRealm, "Foreign key");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _apiKeyService.UpdateAsync(foreign.EntityId, new UpdateApiKeyPayload { DisplayName = "Hijacked" }));

    await UseRealmAsync(otherRealm);
    ApiKey? persisted = await _apiKeyRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Foreign key", persisted.DisplayName.Value);
  }

  private ApiKey CreateApiKey(string displayName)
  {
    Password secret = _passwordManager.GenerateBase64(XApiKey.SecretLength, out _);
    return new ApiKey(ApiKeyId.NewId(Context.RealmId), secret, new DisplayName(displayName), Context.Timestamp, Context.Party);
  }

  private async Task<Realm> CreateRealmAsync(string uniqueSlug)
  {
    Realm realm = new(
      RealmId.NewId(),
      new Slug(uniqueSlug),
      new SigningKey(_encryptionManager.Encrypt(_tokenManager.GenerateSecret())),
      new UniqueNameSettings(),
      new PasswordSettings(),
      requireUniqueEmail: true,
      requireConfirmedAccount: true,
      Context.Timestamp,
      Context.Party);
    await _realmRepository.SaveAsync(realm);
    return realm;
  }

  private async Task<ApiKey> SaveApiKeyInRealmAsync(Realm realm, string displayName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);
    ApiKey apiKey = CreateApiKey(displayName);
    await _apiKeyRepository.SaveAsync(apiKey);
    await UseRealmAsync(original);
    return apiKey;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
