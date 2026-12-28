using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Encryption;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Roles;

[Trait(Traits.Category, Categories.Integration)]
public class RoleIntegrationTests : IntegrationTests
{
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IPasswordManager _passwordManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly IRoleRepository _roleRepository;
  private readonly IRoleService _roleService;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  private Role _role = null!;

  public RoleIntegrationTests()
  {
    _apiKeyRepository = ServiceProvider.GetRequiredService<IApiKeyRepository>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _passwordManager = ServiceProvider.GetRequiredService<IPasswordManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _roleRepository = ServiceProvider.GetRequiredService<IRoleRepository>();
    _roleService = ServiceProvider.GetRequiredService<IRoleService>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _role = CreateRole("admin", "Administrator");
    await _roleRepository.SaveAsync(_role);
  }

  [Fact(DisplayName = "It should create a new role.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = "editor",
      DisplayName = " Editor ",
      Description = "  This is the role for document editors.  ",
      CustomAttributes = { ["scope"] = "articles" }
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    RoleDto role = result.Role;
    AssertRole(role, id, expectedVersion: 2, "editor", "Editor", "This is the role for document editors.", payload.CustomAttributes);

    Role? persisted = await _roleRepository.LoadAsync("editor");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.EntityId);
    Assert.Equal("editor", persisted.UniqueName.Value);
    Assert.Equal("Editor", persisted.DisplayName?.Value);
    Assert.Equal("This is the role for document editors.", persisted.Description?.Value);
    Assert.Equal("articles", persisted.CustomAttributes[new Identifier("scope")].Value);
  }

  [Fact(DisplayName = "It should replace an existing role.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = "administrator",
      DisplayName = "Platform Administrator",
      Description = "  Full access to the realm.  ",
      CustomAttributes = { ["scope"] = "platform" }
    };

    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, _role.EntityId);
    Assert.False(result.Created);

    RoleDto role = result.Role;
    AssertRole(role, _role.EntityId, expectedVersion: 4, payload.UniqueName, payload.DisplayName, payload.Description.Trim(), payload.CustomAttributes);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), role.CreatedOn, TimeSpan.FromSeconds(10));

    Role? persisted = await _roleRepository.LoadAsync(_role.Id);
    Assert.NotNull(persisted);
    Assert.Equal("administrator", persisted.UniqueName.Value);
    Assert.Equal("Platform Administrator", persisted.DisplayName?.Value);
    Assert.Equal("Full access to the realm.", persisted.Description?.Value);
    Assert.Equal("platform", persisted.CustomAttributes[new Identifier("scope")].Value);
  }

  [Fact(DisplayName = "It should update an existing role.")]
  public async Task Given_Role_When_Update_Then_Updated()
  {
    UpdateRolePayload payload = new()
    {
      UniqueName = "moderator",
      DisplayName = new Optional<string>(" Moderator "),
      Description = new Optional<string>("  Can moderate content.  "),
      CustomAttributes = new() { ["scope"] = "comments" }
    };

    RoleDto role = await _roleService.UpdateAsync(_role.EntityId, payload);
    AssertRole(role, _role.EntityId, expectedVersion: 4, payload.UniqueName, "Moderator", "Can moderate content.", payload.CustomAttributes);

    Role? persisted = await _roleRepository.LoadAsync(_role.Id);
    Assert.NotNull(persisted);
    Assert.Equal("moderator", persisted.UniqueName.Value);
    Assert.Equal("Moderator", persisted.DisplayName?.Value);
    Assert.Equal("Can moderate content.", persisted.Description?.Value);
    Assert.Equal("comments", persisted.CustomAttributes[new Identifier("scope")].Value);
  }

  [Fact(DisplayName = "It should delete the role and unassign it from users.")]
  public async Task Given_AssignedUser_When_Delete_Then_DeletedAndUnassigned()
  {
    User user = new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName("member")
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    user.Assign(_role, Context.Timestamp, Context.Party);
    await _userRepository.SaveAsync(user);

    RoleDto? deleted = await _roleService.DeleteAsync(_role.EntityId);
    Assert.NotNull(deleted);
    Assert.Equal(_role.EntityId, deleted.Id);
    Assert.Equal(_role.UniqueName.Value, deleted.UniqueName);

    Assert.Null(await _roleService.ReadAsync(_role.EntityId));
    Assert.Null(await _roleRepository.LoadAsync(_role.UniqueName.Value));

    User? persistedUser = await _userRepository.LoadAsync(user.Id);
    Assert.NotNull(persistedUser);
    Assert.False(persistedUser.HasRole(_role));
    Assert.Empty(await _userRepository.LoadAsync(_role.Id));
  }

  [Fact(DisplayName = "It should delete the role and unassign it from API keys.")]
  public async Task Given_AssignedApiKey_When_Delete_Then_DeletedAndUnassigned()
  {
    Password secret = _passwordManager.GenerateBase64(XApiKey.SecretLength, out _);
    ApiKey apiKey = new(ApiKeyId.NewId(Context.RealmId), secret, new DisplayName("Integration key"), Context.Timestamp, Context.Party);
    apiKey.Assign(_role, Context.Timestamp, Context.Party);
    await _apiKeyRepository.SaveAsync(apiKey);

    RoleDto? deleted = await _roleService.DeleteAsync(_role.EntityId);
    Assert.NotNull(deleted);
    Assert.Equal(_role.EntityId, deleted.Id);

    Assert.Null(await _roleService.ReadAsync(_role.EntityId));
    Assert.Null(await _roleRepository.LoadAsync(_role.UniqueName.Value));

    ApiKey? persistedApiKey = await _apiKeyRepository.LoadAsync(apiKey.Id);
    Assert.NotNull(persistedApiKey);
    Assert.False(persistedApiKey.HasRole(_role));
    Assert.Empty(await _apiKeyRepository.LoadAsync(_role.Id));
  }

  [Fact(DisplayName = "It should return the role found by identifier.")]
  public async Task Given_Role_When_ReadById_Then_Returned()
  {
    RoleDto? role = await _roleService.ReadAsync(_role.EntityId);
    Assert.NotNull(role);
    AssertRole(role, _role.EntityId, _role.Version, _role.UniqueName.Value, _role.DisplayName?.Value, _role.Description?.Value);
  }

  [Fact(DisplayName = "It should return the role found by unique name.")]
  public async Task Given_Role_When_ReadByUniqueName_Then_Returned()
  {
    RoleDto? role = await _roleService.ReadAsync(uniqueName: "ADMIN");
    Assert.NotNull(role);
    AssertRole(role, _role.EntityId, _role.Version, _role.UniqueName.Value, _role.DisplayName?.Value, _role.Description?.Value);
  }

  [Fact(DisplayName = "It should return null when the role was not found.")]
  public async Task Given_Unknown_When_Read_Then_NullReturned()
  {
    Assert.Null(await _roleService.ReadAsync(Guid.NewGuid(), "missing"));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_Roles_When_Search_Then_CorrectResults()
  {
    Role editor = CreateRole("editor", "Editor");
    Role guest = CreateRole("guest", "Guest");
    Role viewer = CreateRole("viewer", "Viewer");
    await _roleRepository.SaveAsync([editor, guest, viewer]);

    SearchRolesPayload payload = new()
    {
      Ids = [_role.EntityId, editor.EntityId, guest.EntityId, viewer.EntityId],
      Search = new TextSearch(["admin"], SearchMode.All),
      Sort = [new SortOption<RoleSort>(RoleSort.UniqueName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 1
    };

    SearchResults<RoleDto> results = await _roleService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    RoleDto match = Assert.Single(results.Items);
    Assert.Equal(_role.EntityId, match.Id);
    Assert.Equal(_role.UniqueName.Value, match.UniqueName);

    SearchResults<RoleDto> page = await _roleService.SearchAsync(new SearchRolesPayload
    {
      Ids = payload.Ids,
      Sort = payload.Sort,
      Offset = 1,
      Limit = 1
    });
    Assert.Equal(4, page.Total);
    Assert.Equal(editor.EntityId, Assert.Single(page.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no role matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchRolesPayload payload = new()
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    };

    SearchResults<RoleDto> results = await _roleService.SearchAsync(payload);
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Theory(DisplayName = "It should treat SQL injection payloads as literal search terms.")]
  [InlineData("' OR 1=1 --")]
  [InlineData("admin'; DROP TABLE")]
  public async Task Given_InjectionPayload_When_Search_Then_EmptyResults(string term)
  {
    SearchResults<RoleDto> results = await _roleService.SearchAsync(new SearchRolesPayload
    {
      Search = new TextSearch([term], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should treat LIKE metacharacters as literal search characters.")]
  public async Task Given_LikeMetacharacters_When_Search_Then_LiteralMatchOnly()
  {
    Role percent = CreateRole("percentrole", "100% Complete");
    Role percentDecoy = CreateRole("percentdecoy", "100X Complete");
    Role underscore = CreateRole("underscorerole", "like_under_score");
    Role underscoreDecoy = CreateRole("underscoredecoy", "likeXunderXscore");
    await _roleRepository.SaveAsync([percent, percentDecoy, underscore, underscoreDecoy]);

    SearchResults<RoleDto> percentResults = await _roleService.SearchAsync(new SearchRolesPayload
    {
      Ids = [percent.EntityId, percentDecoy.EntityId],
      Search = new TextSearch(["100%"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(percent.EntityId, Assert.Single(percentResults.Items).Id);

    SearchResults<RoleDto> underscoreResults = await _roleService.SearchAsync(new SearchRolesPayload
    {
      Ids = [underscore.EntityId, underscoreDecoy.EntityId],
      Search = new TextSearch(["like_under"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(underscore.EntityId, Assert.Single(underscoreResults.Items).Id);
  }

  [Fact(DisplayName = "It should still honour documented search wildcards.")]
  public async Task Given_SearchWildcards_When_Search_Then_WildcardMatchReturned()
  {
    SearchResults<RoleDto> results = await _roleService.SearchAsync(new SearchRolesPayload
    {
      Ids = [_role.EntityId],
      Search = new TextSearch(["Adm*"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(_role.EntityId, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when a unique name conflict occurs.")]
  public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_UniqueNameAlreadyUsedException()
  {
    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = _role.UniqueName.Value
    };
    Guid id = Guid.NewGuid();

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _roleService.CreateOrReplaceAsync(payload, id));
    AssertUniqueNameConflict(exception, id, _role.EntityId, payload.UniqueName);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when a case-insensitive unique name conflict occurs.")]
  public async Task Given_CaseInsensitiveUniqueNameConflict_When_CreateOrReplace_Then_UniqueNameAlreadyUsedException()
  {
    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = "ADMIN"
    };
    Guid id = Guid.NewGuid();

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _roleService.CreateOrReplaceAsync(payload, id));
    AssertUniqueNameConflict(exception, id, _role.EntityId, payload.UniqueName);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when replacing with a unique name that is already used.")]
  public async Task Given_UniqueNameConflict_When_Replace_Then_UniqueNameAlreadyUsedException()
  {
    Role editor = CreateRole("editor");
    await _roleRepository.SaveAsync(editor);

    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = editor.UniqueName.Value
    };

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _roleService.CreateOrReplaceAsync(payload, _role.EntityId));
    AssertUniqueNameConflict(exception, _role.EntityId, editor.EntityId, payload.UniqueName);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when updating to a unique name that is already used.")]
  public async Task Given_UniqueNameConflict_When_Update_Then_UniqueNameAlreadyUsedException()
  {
    Role editor = CreateRole("editor");
    await _roleRepository.SaveAsync(editor);

    UpdateRolePayload payload = new()
    {
      UniqueName = editor.UniqueName.Value
    };

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _roleService.UpdateAsync(_role.EntityId, payload));
    AssertUniqueNameConflict(exception, _role.EntityId, editor.EntityId, payload.UniqueName);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple roles were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    Role editor = CreateRole("editor");
    await _roleRepository.SaveAsync(editor);

    TooManyResultsException<RoleDto> exception = await Assert.ThrowsAsync<TooManyResultsException<RoleDto>>(
      () => _roleService.ReadAsync(_role.EntityId, editor.UniqueName.Value));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should not return a role from another realm.")]
  public async Task Given_OtherRealmRole_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Role foreign = await SaveRoleInRealmAsync(otherRealm, "foreign", "Foreign");

    Assert.Null(await _roleService.ReadAsync(foreign.EntityId));
    Assert.Null(await _roleService.ReadAsync(uniqueName: foreign.UniqueName.Value));

    SearchResults<RoleDto> results = await _roleService.SearchAsync(new SearchRolesPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating a role from another realm.")]
  public async Task Given_OtherRealmRole_When_Update_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Role foreign = await SaveRoleInRealmAsync(otherRealm, "foreign", "Foreign");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _roleService.UpdateAsync(foreign.EntityId, new UpdateRolePayload { DisplayName = new Optional<string>("Hijacked") }));

    await UseRealmAsync(otherRealm);
    Role? persisted = await _roleRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Foreign", persisted.DisplayName?.Value);
  }

  [Fact(DisplayName = "It should create a role when the same unique name exists in another realm.")]
  public async Task Given_SameUniqueNameInOtherRealm_When_CreateOrReplace_Then_Created()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    await SaveRoleInRealmAsync(otherRealm, "shared", "Other Shared");

    CreateOrReplaceRolePayload payload = new()
    {
      UniqueName = "shared",
      DisplayName = "Shared"
    };
    Guid id = Guid.NewGuid();

    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);
    Assert.Equal(id, result.Role.Id);
    Assert.Equal(payload.UniqueName, result.Role.UniqueName);

    await UseRealmAsync(otherRealm);
    RoleDto? foreign = await _roleService.ReadAsync(uniqueName: payload.UniqueName);
    Assert.NotNull(foreign);
    Assert.NotEqual(id, foreign.Id);
  }

  private void AssertRole(
    RoleDto role,
    Guid id,
    long expectedVersion,
    string uniqueName,
    string? displayName,
    string? description,
    IReadOnlyDictionary<string, string>? customAttributes = null)
  {
    Assert.Equal(id, role.Id);
    Assert.Equal(expectedVersion, role.Version);
    Assert.NotNull(role.Realm);
    Assert.Equal(Context.Realm!.Id.ToGuid(), role.Realm.Id);
    Assert.Equal(uniqueName, role.UniqueName);
    Assert.Equal(displayName, role.DisplayName);
    Assert.Equal(description, role.Description);

    if (customAttributes is not null)
    {
      Assert.Equal(customAttributes.Count, role.CustomAttributes.Count);
      foreach (KeyValuePair<string, string> customAttribute in customAttributes)
      {
        Assert.Equal(customAttribute.Value, role.CustomAttributes[customAttribute.Key]);
      }
    }

    Assert.Equal(Context.Party.Principal.Id, role.CreatedBy.Id);
    Assert.Equal(ActorType.User, role.CreatedBy.Type);
    Assert.Equal("admin", role.CreatedBy.DisplayName);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), role.CreatedOn, TimeSpan.FromSeconds(10));
    Assert.Equal(role.CreatedBy, role.UpdatedBy);
    Assert.Equal(role.CreatedOn, role.UpdatedOn, TimeSpan.FromSeconds(10));
  }

  private void AssertUniqueNameConflict(UniqueNameAlreadyUsedException exception, Guid entityId, Guid conflictId, string uniqueName)
  {
    Assert.Equal(Context.RealmId, exception.Data["RealmId"]);
    Assert.Equal(Role.EntityType, exception.Data["EntityType"]);
    Assert.Equal(entityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(uniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Role.UniqueName), exception.Data["PropertyName"]);
  }

  private Role CreateRole(string uniqueName, string? displayName = null)
  {
    Role role = new RoleBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    if (displayName is not null)
    {
      role.Update(
        new Optional<DisplayName>(DisplayName.TryCreate(displayName)),
        description: null,
        customAttributes: null,
        Context.Timestamp,
        Context.Party);
    }
    return role;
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

  private async Task<Role> SaveRoleInRealmAsync(Realm realm, string uniqueName, string? displayName = null)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    Role role = CreateRole(uniqueName, displayName);
    await _roleRepository.SaveAsync(role);

    await UseRealmAsync(original);
    return role;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
