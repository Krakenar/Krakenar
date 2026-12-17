using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Localization;

[Trait(Traits.Category, Categories.Integration)]
public class LanguageIntegrationTests : IntegrationTests
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly ILanguageRepository _languageRepository;
  private readonly ILanguageService _languageService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private Language _language = null!;

  public LanguageIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _languageService = ServiceProvider.GetRequiredService<ILanguageService>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _language = CreateLanguage("en", isDefault: true);
    await _languageRepository.SaveAsync(_language);
  }

  [Fact(DisplayName = "It should create a new language.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceLanguagePayload payload = new("fr");

    Guid id = Guid.NewGuid();
    CreateOrReplaceLanguageResult result = await _languageService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    LanguageDto language = result.Language;
    AssertLanguage(language, id, expectedVersion: 1, "fr", isDefault: false);
    Assert.Empty(language.Translations);

    Language? persisted = await _languageRepository.LoadAsync("fr");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.EntityId);
    Assert.Equal("fr", persisted.Locale.Code);
    Assert.False(persisted.IsDefault);
  }

  [Fact(DisplayName = "It should replace an existing language.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceLanguageResult created = await _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("fr"));
    Assert.True(created.Created);

    CreateOrReplaceLanguagePayload payload = new("fr-CA");
    CreateOrReplaceLanguageResult result = await _languageService.CreateOrReplaceAsync(payload, created.Language.Id);
    Assert.False(result.Created);

    AssertLanguage(result.Language, created.Language.Id, expectedVersion: 2, "fr-CA", isDefault: false);

    Language? persisted = await _languageRepository.LoadAsync("fr-CA");
    Assert.NotNull(persisted);
    Assert.Equal(created.Language.Id, persisted.EntityId);
    Assert.Null(await _languageRepository.LoadAsync("fr"));
  }

  [Fact(DisplayName = "It should update language translations.")]
  public async Task Given_Language_When_UpdateTranslations_Then_TranslationsUpdated()
  {
    CreateOrReplaceLanguageResult created = await _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("fr"));

    UpdateLanguageTranslationsPayload payload = new()
    {
      Translations =
      [
        new TranslationUpdate("welcome", " Bienvenue "),
        new TranslationUpdate("goodbye", "Au revoir")
      ]
    };
    LanguageDto language = await _languageService.UpdateTranslationsAsync(created.Language.Id, payload);

    Assert.Equal(2, language.Version);
    Assert.Contains(language.Translations, translation => translation.Key == "welcome" && translation.Value == "Bienvenue");
    Assert.Contains(language.Translations, translation => translation.Key == "goodbye" && translation.Value == "Au revoir");

    payload = new()
    {
      Translations =
      [
        new TranslationUpdate("welcome", "   "),
        new TranslationUpdate("hello", "Bonjour")
      ]
    };
    language = await _languageService.UpdateTranslationsAsync(created.Language.Id, payload);
    Assert.Equal(3, language.Version);
    Assert.DoesNotContain(language.Translations, translation => translation.Key == "welcome");
    Assert.Contains(language.Translations, translation => translation.Key == "goodbye" && translation.Value == "Au revoir");
    Assert.Contains(language.Translations, translation => translation.Key == "hello" && translation.Value == "Bonjour");

    Language? persisted = await _languageRepository.LoadAsync(new LanguageId(Context.RealmId, created.Language.Id));
    Assert.NotNull(persisted);
    Assert.False(persisted.Translations.ContainsKey(new Identifier("welcome")));
    Assert.Equal("Au revoir", persisted.Translations[new Identifier("goodbye")].Value);
    Assert.Equal("Bonjour", persisted.Translations[new Identifier("hello")].Value);
  }

  [Fact(DisplayName = "It should set a language as default.")]
  public async Task Given_Language_When_SetDefault_Then_DefaultChanged()
  {
    CreateOrReplaceLanguageResult created = await _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("fr"));

    LanguageDto language = await _languageService.SetDefaultAsync(created.Language.Id);
    Assert.True(language.IsDefault);
    Assert.Equal("fr", language.Locale.Code);

    Language defaultLanguage = await _languageRepository.LoadDefaultAsync();
    Assert.Equal(created.Language.Id, defaultLanguage.EntityId);

    Language? previous = await _languageRepository.LoadAsync(_language.Id);
    Assert.NotNull(previous);
    Assert.False(previous.IsDefault);
  }

  [Fact(DisplayName = "It should delete an existing language.")]
  public async Task Given_Exist_When_Delete_Then_Deleted()
  {
    CreateOrReplaceLanguageResult created = await _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("fr"));

    LanguageDto language = await _languageService.DeleteAsync(created.Language.Id);
    Assert.Equal(created.Language.Id, language.Id);
    Assert.Equal("fr", language.Locale.Code);

    Assert.Null(await _languageService.ReadAsync(created.Language.Id));
    Assert.Null(await _languageRepository.LoadAsync("fr"));
  }

  [Fact(DisplayName = "It should throw CannotDeleteDefaultLanguageException when deleting the default language.")]
  public async Task Given_DefaultLanguage_When_Delete_Then_CannotDeleteDefaultLanguageException()
  {
    CannotDeleteDefaultLanguageException exception = await Assert.ThrowsAsync<CannotDeleteDefaultLanguageException>(
      () => _languageService.DeleteAsync(_language.EntityId));
    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(_language.EntityId, exception.Data["LanguageId"]);

    Language? persisted = await _languageRepository.LoadAsync(_language.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.IsDefault);
  }

  [Fact(DisplayName = "It should return the correct language when found by id.")]
  public async Task Given_Id_When_Read_Then_Found()
  {
    LanguageDto? language = await _languageService.ReadAsync(_language.EntityId);
    Assert.NotNull(language);
    AssertLanguage(language, _language.EntityId, expectedVersion: 1, "en", isDefault: true);
  }

  [Fact(DisplayName = "It should return the correct language when found by locale.")]
  public async Task Given_Locale_When_Read_Then_Found()
  {
    LanguageDto? language = await _languageService.ReadAsync(locale: "EN");
    Assert.NotNull(language);
    Assert.Equal(_language.EntityId, language.Id);
    Assert.Equal("en", language.Locale.Code);
    Assert.True(language.IsDefault);
  }

  [Fact(DisplayName = "It should return the default language.")]
  public async Task Given_Default_When_Read_Then_Found()
  {
    LanguageDto? language = await _languageService.ReadAsync(isDefault: true);
    Assert.NotNull(language);
    Assert.Equal(_language.EntityId, language.Id);
    Assert.True(language.IsDefault);
  }

  [Fact(DisplayName = "It should return null when language was not found.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _languageService.ReadAsync(Guid.NewGuid()));
    Assert.Null(await _languageService.ReadAsync(locale: "de"));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_Languages_When_Search_Then_CorrectResults()
  {
    Language french = CreateLanguage("fr");
    Language german = CreateLanguage("de");
    Language spanish = CreateLanguage("es");
    await _languageRepository.SaveAsync([french, german, spanish]);

    SearchLanguagesPayload payload = new()
    {
      Ids = [_language.EntityId, french.EntityId, german.EntityId],
      Search = new TextSearch(["fr", "French"], SearchMode.Any),
      Sort = [new SortOption<LanguageSort>(LanguageSort.Code, SortDirection.Ascending)],
      Offset = 0,
      Limit = 10
    };
    SearchResults<LanguageDto> results = await _languageService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    Assert.Equal(french.EntityId, Assert.Single(results.Items).Id);

    payload = new()
    {
      Ids = [french.EntityId, german.EntityId, spanish.EntityId],
      Sort = [new SortOption<LanguageSort>(LanguageSort.Code, SortDirection.Ascending)],
      Offset = 1,
      Limit = 1
    };
    results = await _languageService.SearchAsync(payload);
    Assert.Equal(3, results.Total);
    Assert.Equal(spanish.EntityId, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no language matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<LanguageDto> results = await _languageService.SearchAsync(new SearchLanguagesPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should throw LocaleAlreadyUsedException when creating a language with a used locale.")]
  public async Task Given_LocaleConflict_When_CreateOrReplace_Then_LocaleAlreadyUsedException()
  {
    LocaleAlreadyUsedException exception = await Assert.ThrowsAsync<LocaleAlreadyUsedException>(
      () => _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("EN")));
    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(_language.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("EN", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Language.Locale), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw LocaleAlreadyUsedException when replacing a language with a used locale.")]
  public async Task Given_LocaleConflict_When_Replace_Then_LocaleAlreadyUsedException()
  {
    Language french = CreateLanguage("fr");
    await _languageRepository.SaveAsync(french);

    LocaleAlreadyUsedException exception = await Assert.ThrowsAsync<LocaleAlreadyUsedException>(
      () => _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("EN"), french.EntityId));
    Assert.Equal(french.EntityId, exception.Data["LanguageId"]);
    Assert.Equal(_language.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("EN", exception.Data["AttemptedValue"]);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple languages were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    Language french = CreateLanguage("fr");
    await _languageRepository.SaveAsync(french);

    TooManyResultsException<LanguageDto> exception = await Assert.ThrowsAsync<TooManyResultsException<LanguageDto>>(
      () => _languageService.ReadAsync(_language.EntityId, french.Locale.Code));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should not return a language from another realm.")]
  public async Task Given_OtherRealmLanguage_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Language foreign = await SaveLanguageInRealmAsync(otherRealm, "fr");

    Assert.Null(await _languageService.ReadAsync(foreign.EntityId));
    Assert.Null(await _languageService.ReadAsync(locale: foreign.Locale.Code));

    SearchResults<LanguageDto> results = await _languageService.SearchAsync(new SearchLanguagesPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should create a language when the identifier belongs to another realm.")]
  public async Task Given_OtherRealmLanguageId_When_CreateOrReplace_Then_CreatedInCurrentRealm()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Language foreign = await SaveLanguageInRealmAsync(otherRealm, "fr");

    CreateOrReplaceLanguageResult result = await _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("de"), foreign.EntityId);
    Assert.True(result.Created);
    Assert.Equal(foreign.EntityId, result.Language.Id);
    Assert.Equal("de", result.Language.Locale.Code);

    LanguageDto? current = await _languageService.ReadAsync(foreign.EntityId);
    Assert.NotNull(current);
    Assert.Equal("de", current.Locale.Code);

    await UseRealmAsync(otherRealm);
    Language? persisted = await _languageRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("fr", persisted.Locale.Code);
    LanguageDto? foreignDto = await _languageService.ReadAsync(foreign.EntityId);
    Assert.NotNull(foreignDto);
    Assert.Equal("fr", foreignDto.Locale.Code);
  }

  [Fact(DisplayName = "It should create a language when the same locale exists in another realm.")]
  public async Task Given_SameLocaleInOtherRealm_When_CreateOrReplace_Then_Created()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    await SaveLanguageInRealmAsync(otherRealm, "fr");

    CreateOrReplaceLanguageResult result = await _languageService.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("fr"));
    Assert.True(result.Created);
    Assert.Equal("fr", result.Language.Locale.Code);
  }

  [Fact(DisplayName = "It should hide the platform language while a realm is selected.")]
  public async Task Given_RealmContext_When_Read_Then_PlatformLanguageHidden()
  {
    LanguageDto? language = await _languageService.ReadAsync(locale: "en");
    Assert.NotNull(language);
    Assert.Equal(_language.EntityId, language.Id);
    Assert.Equal(Context.Realm!.Id.ToGuid(), language.Realm?.Id);

    SearchResults<LanguageDto> results = await _languageService.SearchAsync(new SearchLanguagesPayload { Limit = 20 });
    Assert.All(results.Items, item => Assert.Equal(Context.Realm.Id.ToGuid(), item.Realm?.Id));
  }

  private Language CreateLanguage(string locale, bool isDefault = false)
  {
    return new Language(LanguageId.NewId(Context.RealmId), new Locale(locale), isDefault, Context.Timestamp, Context.Party);
  }

  private void AssertLanguage(LanguageDto language, Guid id, long expectedVersion, string locale, bool isDefault)
  {
    Assert.Equal(id, language.Id);
    Assert.Equal(expectedVersion, language.Version);
    Assert.Equal(locale, language.Locale.Code);
    Assert.Equal(isDefault, language.IsDefault);
    Assert.Equal(Context.Realm?.Id.ToGuid(), language.Realm?.Id);
    AssertActor(language.CreatedBy);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), language.CreatedOn, TimeSpan.FromSeconds(10));
    Assert.Equal(language.CreatedBy, language.UpdatedBy);
    Assert.Equal(language.CreatedOn, language.UpdatedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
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

  private async Task<Language> SaveLanguageInRealmAsync(Realm realm, string locale)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    Language language = CreateLanguage(locale, isDefault: true);
    await _languageRepository.SaveAsync(language);

    await UseRealmAsync(original);
    return language;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
