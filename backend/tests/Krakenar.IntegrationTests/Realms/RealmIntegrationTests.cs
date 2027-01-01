using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Settings;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Realms;

[Trait(Traits.Category, Categories.Integration)]
public class RealmIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IEncryptionManager _encryptionManager;
  private readonly ILanguageRepository _languageRepository;
  private readonly ILanguageService _languageService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly IRealmService _realmService;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  private Realm _realm = null!;

  public RealmIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _languageService = ServiceProvider.GetRequiredService<ILanguageService>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _realmService = ServiceProvider.GetRequiredService<IRealmService>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _realm = Context.Realm!;
    Context.Realm = null;
    Context.RealmRowId = null;
  }

  [Fact(DisplayName = "It should create a new realm.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceRealmPayload payload = new()
    {
      UniqueSlug = "Atlas",
      DisplayName = " Atlas Realm ",
      Description = "  A realm for integration tests.  ",
      Url = " https://atlas.example.com ",
      RequireUniqueEmail = true,
      RequireConfirmedAccount = true,
      CustomAttributes = { ["region"] = " east " }
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceRealmResult result = await _realmService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    RealmDto realm = result.Realm;
    AssertRealm(realm, id, "atlas", "Atlas Realm", "A realm for integration tests.", "https://atlas.example.com", payload);

    Realm? persisted = await _realmRepository.LoadAsync("atlas");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.Id.ToGuid());
    Assert.Equal("Atlas Realm", persisted.DisplayName?.Value);
    Assert.Equal("east", persisted.CustomAttributes[new Identifier("region")].Value);

    await AssertDefaultLanguageAsync(persisted, "en");
  }

  [Fact(DisplayName = "It should keep a single default language when a realm is replaced.")]
  public async Task Given_CreatedRealm_When_Replace_Then_DefaultLanguageUnchanged()
  {
    CreateOrReplaceRealmResult created = await _realmService.CreateOrReplaceAsync(new CreateOrReplaceRealmPayload("atlas"), Guid.NewGuid());
    Assert.True(created.Created);

    Realm persisted = Assert.IsType<Realm>(await _realmRepository.LoadAsync("atlas"));
    LanguageDto original = await ReadDefaultLanguageAsync(persisted);
    await UsePlatformAsync();

    CreateOrReplaceRealmResult replaced = await _realmService.CreateOrReplaceAsync(new CreateOrReplaceRealmPayload("atlas-realm")
    {
      DisplayName = "Atlas"
    }, created.Realm.Id);
    Assert.False(replaced.Created);

    persisted = Assert.IsType<Realm>(await _realmRepository.LoadAsync(new RealmId(created.Realm.Id)));
    LanguageDto current = await ReadDefaultLanguageAsync(persisted);
    Assert.Equal(original.Id, current.Id);
    Assert.Equal("en", current.Locale.Code);
    Assert.True(current.IsDefault);

    int languageCount = await _database.Languages.AsNoTracking().CountAsync(x => x.Realm!.StreamId == persisted.Id.Value);
    Assert.Equal(1, languageCount);
  }

  [Fact(DisplayName = "It should persist custom password and unique-name settings when a realm is created.")]
  public async Task Given_CustomSettings_When_CreateOrReplace_Then_SettingsReloaded()
  {
    CreateOrReplaceRealmPayload payload = new()
    {
      UniqueSlug = "argon",
      UniqueNameSettings = new UniqueNameSettingsDto("abcXYZ012-_"),
      PasswordSettings = new PasswordSettingsDto(10, 4, false, true, true, false, "Argon2id")
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceRealmResult result = await _realmService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);
    Assert.Equal("abcXYZ012-_", result.Realm.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(10, result.Realm.PasswordSettings.RequiredLength);
    Assert.Equal(4, result.Realm.PasswordSettings.RequiredUniqueChars);
    Assert.False(result.Realm.PasswordSettings.RequireNonAlphanumeric);
    Assert.False(result.Realm.PasswordSettings.RequireDigit);
    Assert.Equal("Argon2id", result.Realm.PasswordSettings.HashingStrategy);

    Realm persisted = Assert.IsType<Realm>(await _realmRepository.LoadAsync(new RealmId(id)));
    Assert.Equal("abcXYZ012-_", persisted.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(10, persisted.PasswordSettings.RequiredLength);
    Assert.Equal(4, persisted.PasswordSettings.RequiredUniqueChars);
    Assert.False(persisted.PasswordSettings.RequireNonAlphanumeric);
    Assert.True(persisted.PasswordSettings.RequireLowercase);
    Assert.True(persisted.PasswordSettings.RequireUppercase);
    Assert.False(persisted.PasswordSettings.RequireDigit);
    Assert.Equal("Argon2id", persisted.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should replace an existing realm.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceRealmPayload payload = new()
    {
      UniqueSlug = "kraken-platform",
      DisplayName = "Kraken Platform",
      Description = "  The main realm.  ",
      Url = "https://kraken.example.com",
      RequireUniqueEmail = true,
      RequireConfirmedAccount = false,
      CustomAttributes = { ["tier"] = "production" }
    };

    CreateOrReplaceRealmResult result = await _realmService.CreateOrReplaceAsync(payload, _realm.Id.ToGuid());
    Assert.False(result.Created);
    AssertRealm(result.Realm, _realm.Id.ToGuid(), payload.UniqueSlug, payload.DisplayName, payload.Description.Trim(), payload.Url, payload);

    Realm? persisted = await _realmRepository.LoadAsync(_realm.Id);
    Assert.NotNull(persisted);
    Assert.Equal("kraken-platform", persisted.UniqueSlug.Value);
    Assert.Equal("production", persisted.CustomAttributes[new Identifier("tier")].Value);
  }

  [Fact(DisplayName = "It should update an existing realm.")]
  public async Task Given_Realm_When_Update_Then_Updated()
  {
    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "kraken-updated",
      DisplayName = new Optional<string>(" Updated Kraken "),
      Description = new Optional<string>("  Updated description.  "),
      Url = new Optional<string>(" https://updated.example.com "),
      RequireConfirmedAccount = false,
      CustomAttributes = new() { ["tier"] = "staging" }
    };

    RealmDto realm = await _realmService.UpdateAsync(_realm.Id.ToGuid(), payload);
    Assert.Equal("kraken-updated", realm.UniqueSlug);
    Assert.Equal("Updated Kraken", realm.DisplayName);
    Assert.Equal("Updated description.", realm.Description);
    Assert.Equal("https://updated.example.com", realm.Url);
    Assert.False(realm.RequireConfirmedAccount);
    Assert.Equal("staging", realm.CustomAttributes["tier"]);

    Realm? persisted = await _realmRepository.LoadAsync(_realm.Id);
    Assert.NotNull(persisted);
    Assert.Equal("kraken-updated", persisted.UniqueSlug.Value);
  }

  [Fact(DisplayName = "It should persist updated password and unique-name settings.")]
  public async Task Given_Realm_When_UpdateSettings_Then_SettingsReloaded()
  {
    UpdateRealmPayload payload = new()
    {
      UniqueNameSettings = new UniqueNameSettingsDto("abcXYZ"),
      PasswordSettings = new PasswordSettingsDto(12, 5, false, false, true, false, "Argon2id")
    };

    RealmDto realm = await _realmService.UpdateAsync(_realm.Id.ToGuid(), payload);
    Assert.Equal("abcXYZ", realm.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(12, realm.PasswordSettings.RequiredLength);
    Assert.Equal(5, realm.PasswordSettings.RequiredUniqueChars);
    Assert.Equal("Argon2id", realm.PasswordSettings.HashingStrategy);

    Realm persisted = Assert.IsType<Realm>(await _realmRepository.LoadAsync(_realm.Id));
    Assert.Equal("abcXYZ", persisted.UniqueNameSettings.AllowedCharacters);
    Assert.Equal(12, persisted.PasswordSettings.RequiredLength);
    Assert.Equal(5, persisted.PasswordSettings.RequiredUniqueChars);
    Assert.False(persisted.PasswordSettings.RequireNonAlphanumeric);
    Assert.False(persisted.PasswordSettings.RequireLowercase);
    Assert.True(persisted.PasswordSettings.RequireUppercase);
    Assert.False(persisted.PasswordSettings.RequireDigit);
    Assert.Equal("Argon2id", persisted.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should delete an empty realm.")]
  public async Task Given_EmptyRealm_When_Delete_Then_Deleted()
  {
    RealmDto deleted = await _realmService.DeleteAsync(_realm.Id.ToGuid());
    Assert.Equal(_realm.Id.ToGuid(), deleted.Id);

    Assert.Null(await _realmService.ReadAsync(_realm.Id.ToGuid()));
    Assert.Null(await _realmRepository.LoadAsync(_realm.UniqueSlug.Value));
  }

  [Fact(DisplayName = "It should delete the default language when a created realm is deleted.")]
  public async Task Given_CreatedRealm_When_Delete_Then_DefaultLanguageRemoved()
  {
    CreateOrReplaceRealmResult created = await _realmService.CreateOrReplaceAsync(new CreateOrReplaceRealmPayload("atlas"), Guid.NewGuid());
    Assert.True(created.Created);

    Realm persisted = Assert.IsType<Realm>(await _realmRepository.LoadAsync("atlas"));
    LanguageDto language = await ReadDefaultLanguageAsync(persisted);
    _database.ChangeTracker.Clear();
    await UsePlatformAsync();

    RealmDto deleted = await _realmService.DeleteAsync(created.Realm.Id);
    Assert.Equal(created.Realm.Id, deleted.Id);

    Assert.Empty(await _database.Languages.AsNoTracking().Where(x => x.Id == language.Id).ToArrayAsync());
    Assert.Empty(await _database.Languages.AsNoTracking().Include(x => x.Realm).Where(x => x.Realm!.StreamId == persisted.Id.Value).ToArrayAsync());

    LanguageDto? platform = await _languageService.ReadAsync(isDefault: true);
    Assert.NotNull(platform);
    Assert.Equal("en", platform.Locale.Code);
    Assert.Null(platform.Realm);
  }

  [Fact(DisplayName = "It should rotate the realm signing key.")]
  public async Task Given_Realm_When_RotateSigningKey_Then_SigningKeyChanged()
  {
    string previous = _realm.SigningKey.Value;

    RealmDto realm = await _realmService.RotateSigningKeyAsync(_realm.Id.ToGuid());
    Assert.Equal(_realm.Id.ToGuid(), realm.Id);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), realm.SigningKeyChangedOn, TimeSpan.FromSeconds(10));
    AssertActor(realm.SigningKeyChangedBy);

    Realm? persisted = await _realmRepository.LoadAsync(_realm.Id);
    Assert.NotNull(persisted);
    Assert.NotEqual(previous, persisted.SigningKey.Value);
    Assert.False(string.IsNullOrWhiteSpace(_encryptionManager.Decrypt(persisted.SigningKey.Value)));
  }

  [Fact(DisplayName = "It should return the realm found by identifier.")]
  public async Task Given_Realm_When_ReadById_Then_Returned()
  {
    RealmDto? realm = await _realmService.ReadAsync(_realm.Id.ToGuid());
    Assert.NotNull(realm);
    Assert.Equal(_realm.Id.ToGuid(), realm.Id);
    Assert.Equal(_realm.UniqueSlug.Value, realm.UniqueSlug);
  }

  [Fact(DisplayName = "It should return the realm found by unique slug.")]
  public async Task Given_Realm_When_ReadByUniqueSlug_Then_Returned()
  {
    RealmDto? realm = await _realmService.ReadAsync(uniqueSlug: "KRAKEN");
    Assert.NotNull(realm);
    Assert.Equal(_realm.Id.ToGuid(), realm.Id);
  }

  [Fact(DisplayName = "It should return null when the realm was not found.")]
  public async Task Given_Unknown_When_Read_Then_NullReturned()
  {
    Assert.Null(await _realmService.ReadAsync(Guid.NewGuid(), "missing"));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_Realms_When_Search_Then_CorrectResults()
  {
    Realm atlas = await SaveRealmAsync("atlas", "Atlas");
    Realm boreal = await SaveRealmAsync("boreal", "Boreal");
    Realm cobalt = await SaveRealmAsync("cobalt", "Cobalt");

    SearchRealmsPayload payload = new()
    {
      Ids = [_realm.Id.ToGuid(), atlas.Id.ToGuid(), boreal.Id.ToGuid(), cobalt.Id.ToGuid()],
      Search = new TextSearch(["atlas"], SearchMode.All),
      Sort = [new SortOption<RealmSort>(RealmSort.UniqueSlug, SortDirection.Ascending)],
      Offset = 0,
      Limit = 1
    };

    SearchResults<RealmDto> results = await _realmService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    Assert.Equal(atlas.Id.ToGuid(), Assert.Single(results.Items).Id);

    SearchResults<RealmDto> page = await _realmService.SearchAsync(new SearchRealmsPayload
    {
      Ids = payload.Ids,
      Sort = payload.Sort,
      Offset = 1,
      Limit = 1
    });
    Assert.Equal(4, page.Total);
    Assert.Equal(boreal.Id.ToGuid(), Assert.Single(page.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no realm matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<RealmDto> results = await _realmService.SearchAsync(new SearchRealmsPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should throw UniqueSlugAlreadyUsedException when a unique slug conflict occurs.")]
  public async Task Given_UniqueSlugConflict_When_CreateOrReplace_Then_UniqueSlugAlreadyUsedException()
  {
    CreateOrReplaceRealmPayload payload = new() { UniqueSlug = _realm.UniqueSlug.Value };
    Guid id = Guid.NewGuid();

    UniqueSlugAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _realmService.CreateOrReplaceAsync(payload, id));
    AssertSlugConflict(exception, id, _realm.Id.ToGuid(), payload.UniqueSlug);
  }

  [Fact(DisplayName = "It should throw UniqueSlugAlreadyUsedException when a case-insensitive unique slug conflict occurs.")]
  public async Task Given_CaseInsensitiveUniqueSlugConflict_When_CreateOrReplace_Then_UniqueSlugAlreadyUsedException()
  {
    CreateOrReplaceRealmPayload payload = new() { UniqueSlug = "KRAKEN" };
    Guid id = Guid.NewGuid();

    UniqueSlugAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _realmService.CreateOrReplaceAsync(payload, id));
    AssertSlugConflict(exception, id, _realm.Id.ToGuid(), "kraken");
  }

  [Fact(DisplayName = "It should throw UniqueSlugAlreadyUsedException when replacing with a unique slug that is already used.")]
  public async Task Given_UniqueSlugConflict_When_Replace_Then_UniqueSlugAlreadyUsedException()
  {
    Realm atlas = await SaveRealmAsync("atlas", "Atlas");
    CreateOrReplaceRealmPayload payload = new() { UniqueSlug = atlas.UniqueSlug.Value };

    UniqueSlugAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _realmService.CreateOrReplaceAsync(payload, _realm.Id.ToGuid()));
    AssertSlugConflict(exception, _realm.Id.ToGuid(), atlas.Id.ToGuid(), payload.UniqueSlug);
  }

  [Fact(DisplayName = "It should throw UniqueSlugAlreadyUsedException when updating to a unique slug that is already used.")]
  public async Task Given_UniqueSlugConflict_When_Update_Then_UniqueSlugAlreadyUsedException()
  {
    Realm atlas = await SaveRealmAsync("atlas", "Atlas");
    UpdateRealmPayload payload = new() { UniqueSlug = atlas.UniqueSlug.Value };

    UniqueSlugAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _realmService.UpdateAsync(_realm.Id.ToGuid(), payload));
    AssertSlugConflict(exception, _realm.Id.ToGuid(), atlas.Id.ToGuid(), payload.UniqueSlug);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple realms were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    Realm atlas = await SaveRealmAsync("atlas", "Atlas");

    TooManyResultsException<RealmDto> exception = await Assert.ThrowsAsync<TooManyResultsException<RealmDto>>(
      () => _realmService.ReadAsync(_realm.Id.ToGuid(), atlas.UniqueSlug.Value));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should throw PermissionDeniedException when updating a realm while a realm context is set.")]
  public async Task Given_RealmContext_When_Update_Then_PermissionDeniedException()
  {
    await UseRealmAsync(_realm);

    PermissionDeniedException exception = await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _realmService.UpdateAsync(_realm.Id.ToGuid(), new UpdateRealmPayload { DisplayName = new Optional<string>("Denied") }));
    Assert.Equal(Actions.Update, exception.Data["Action"]);

    await UsePlatformAsync();
    Realm? persisted = await _realmRepository.LoadAsync(_realm.Id);
    Assert.NotNull(persisted);
    Assert.Null(persisted.DisplayName);
  }

  private void AssertRealm(RealmDto realm, Guid id, string uniqueSlug, string? displayName, string? description, string? url, CreateOrReplaceRealmPayload payload)
  {
    Assert.Equal(id, realm.Id);
    Assert.Equal(uniqueSlug, realm.UniqueSlug);
    Assert.Equal(displayName, realm.DisplayName);
    Assert.Equal(description, realm.Description);
    Assert.Equal(url, realm.Url);
    Assert.Equal(payload.RequireUniqueEmail, realm.RequireUniqueEmail);
    Assert.Equal(payload.RequireConfirmedAccount, realm.RequireConfirmedAccount);
    foreach (KeyValuePair<string, string> customAttribute in payload.CustomAttributes)
    {
      Assert.Equal(customAttribute.Value.Trim(), realm.CustomAttributes[customAttribute.Key.Trim()]);
    }
    AssertActor(realm.CreatedBy);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), realm.CreatedOn, TimeSpan.FromSeconds(10));
    Assert.Equal(realm.CreatedBy, realm.UpdatedBy);
    Assert.Equal(realm.CreatedOn, realm.UpdatedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
    Assert.Null(actor.RealmId);
  }

  private static void AssertSlugConflict(UniqueSlugAlreadyUsedException exception, Guid realmId, Guid conflictId, string uniqueSlug)
  {
    Assert.Equal(realmId, exception.Data["RealmId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(uniqueSlug, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Realm.UniqueSlug), exception.Data["PropertyName"]);
  }

  private async Task<Realm> SaveRealmAsync(string uniqueSlug, string displayName)
  {
    Realm realm = new RealmBuilder()
      .WithUniqueSlug(uniqueSlug)
      .WithSigningKey(new SigningKey(_encryptionManager.Encrypt(_tokenManager.GenerateSecret())))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    realm.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(displayName)),
      description: null,
      url: null,
      uniqueNameSettings: null,
      passwordSettings: null,
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null,
      Context.Timestamp,
      Context.Party);
    await _realmRepository.SaveAsync(realm);
    return realm;
  }

  private User CreateUser(string uniqueName)
  {
    return new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }

  private async Task AssertDefaultLanguageAsync(Realm realm, string locale)
  {
    LanguageDto language = await ReadDefaultLanguageAsync(realm);
    Assert.True(language.IsDefault);
    Assert.Equal(locale, language.Locale.Code);
    Assert.Equal(realm.Id.ToGuid(), language.Realm?.Id);
    Assert.Equal(1, language.Version);
    AssertActor(language.CreatedBy);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), language.CreatedOn, TimeSpan.FromSeconds(10));
    Assert.Equal(language.CreatedBy, language.UpdatedBy);
    Assert.Equal(language.CreatedOn, language.UpdatedOn, TimeSpan.FromSeconds(10));

    Language persisted = Assert.IsType<Language>(await _languageRepository.LoadAsync(locale));
    Assert.True(persisted.IsDefault);
    Assert.Equal(realm.Id, persisted.RealmId);
    Assert.Equal(language.Id, persisted.EntityId);

    LanguageEntity entity = await _database.Languages.AsNoTracking().Include(x => x.Realm).SingleAsync(x => x.StreamId == persisted.Id.Value);
    Assert.Equal(realm.Id.Value, entity.Realm?.StreamId);
    Assert.True(entity.IsDefault);
    Assert.Equal(locale, entity.Code);
    Assert.Equal(1, await _database.Languages.AsNoTracking().CountAsync(x => x.Realm!.StreamId == realm.Id.Value));

    await UsePlatformAsync();

    LanguageDto? platform = await _languageService.ReadAsync(isDefault: true);
    Assert.NotNull(platform);
    Assert.Equal("en", platform.Locale.Code);
    Assert.Null(platform.Realm);
    Assert.NotEqual(language.Id, platform.Id);
  }

  private async Task<LanguageDto> ReadDefaultLanguageAsync(Realm realm)
  {
    await UseRealmAsync(realm);
    LanguageDto? language = await _languageService.ReadAsync(isDefault: true);
    return Assert.IsType<LanguageDto>(language);
  }

  private Task UsePlatformAsync()
  {
    Context.Realm = null;
    Context.RealmRowId = null;
    return Task.CompletedTask;
  }
}
