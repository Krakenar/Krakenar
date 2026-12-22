using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class ContentIntegrationTests : IntegrationTests
{
  private readonly IContentRepository _contentRepository;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IEncryptionManager _encryptionManager;
  private readonly ILanguageRepository _languageRepository;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private ContentType _articleType = null!;
  private ContentType _pageType = null!;
  private Language _english = null!;
  private Language _french = null!;
  private Content _article = null!;
  private Content _settings = null!;

  public ContentIntegrationTests()
  {
    _contentRepository = ServiceProvider.GetRequiredService<IContentRepository>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _english = CreateLanguage("en", isDefault: true);
    _french = CreateLanguage("fr");
    await _languageRepository.SaveAsync([_english, _french]);

    _articleType = CreateContentType("article", "Article", "An article.", isInvariant: false);
    _pageType = CreateContentType("page", "Page", "A page.", isInvariant: true);
    await _contentTypeRepository.SaveAsync([_articleType, _pageType]);

    _article = CreateContent(_articleType, "the-clean-architecture", "The Clean Architecture", "An article about architecture.", _english);
    _settings = CreateContent(_pageType, "site-settings", "Site Settings", "Global settings.");
    await _contentRepository.SaveAsync([_article, _settings]);
  }

  [Fact(DisplayName = "It should create a new invariant content.")]
  public async Task Given_Invariant_When_Create_Then_Created()
  {
    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "about")
    {
      DisplayName = " About ",
      Description = "  The about page.  "
    };

    CreateOrReplaceContentResult result = await _contentService.CreateOrReplaceAsync(payload);
    Assert.True(result.Created);
    ContentDto content = result.Content;

    AssertContent(content, content.Id, _pageType, version: 1, uniqueName: "about", displayName: "About", description: "The about page.");
    Assert.Empty(content.Locales);

    Content? persisted = await _contentRepository.LoadAsync(new ContentId(Context.RealmId, content.Id));
    Assert.NotNull(persisted);
    Assert.Equal("about", persisted.Invariant.UniqueName.Value);
    Assert.Equal("About", persisted.Invariant.DisplayName?.Value);
    Assert.Equal("The about page.", persisted.Invariant.Description?.Value);
    Assert.Empty(persisted.Locales);
  }

  [Fact(DisplayName = "It should create a new localized content.")]
  public async Task Given_Localized_When_Create_Then_Created()
  {
    Guid id = Guid.NewGuid();
    CreateOrReplaceContentPayload payload = new(_articleType.EntityId.ToString(), "onion-architecture")
    {
      DisplayName = " Onion Architecture ",
      Description = "  Layered architecture.  "
    };

    CreateOrReplaceContentResult created = await _contentService.CreateOrReplaceAsync(payload, id);
    Assert.True(created.Created);
    ContentDto content = await _contentService.SaveLocaleAsync(id, $" {_english.Locale.Code} ", new SaveContentLocalePayload("onion-architecture")
    {
      DisplayName = " Onion Architecture ",
      Description = "  Layered architecture.  "
    });

    AssertContent(content, id, _articleType, version: 2, uniqueName: "onion-architecture", displayName: "Onion Architecture", description: "Layered architecture.");
    ContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(_english.EntityId, locale.Language?.Id);
    Assert.Equal("onion-architecture", locale.UniqueName);
    Assert.Equal("Onion Architecture", locale.DisplayName);
    Assert.Equal("Layered architecture.", locale.Description);

    Content? persisted = await _contentRepository.LoadAsync(new ContentId(Context.RealmId, id));
    Assert.NotNull(persisted);
    Assert.True(persisted.HasLocale(_english.Id));
    Assert.Equal("onion-architecture", persisted.FindLocale(_english.Id).UniqueName.Value);
  }

  [Fact(DisplayName = "It should replace an existing content invariant.")]
  public async Task Given_Exist_When_Replace_Then_Updated()
  {
    CreateOrReplaceContentPayload payload = new(_articleType.UniqueName.Value, "The_Clean_Architecture")
    {
      DisplayName = " The Clean Architecture ",
      Description = "  Updated description.  "
    };

    CreateOrReplaceContentResult result = await _contentService.CreateOrReplaceAsync(payload, _article.EntityId);
    Assert.False(result.Created);
    ContentDto content = result.Content;

    AssertContent(content, _article.EntityId, _articleType, version: 3, uniqueName: "The_Clean_Architecture", displayName: "The Clean Architecture", description: "Updated description.");
    ContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(_article.Invariant.UniqueName.Value, locale.UniqueName);

    Content? persisted = await _contentRepository.LoadAsync(_article.Id);
    Assert.NotNull(persisted);
    Assert.Equal("The_Clean_Architecture", persisted.Invariant.UniqueName.Value);
    Assert.Equal("the-clean-architecture", persisted.FindLocale(_english.Id).UniqueName.Value);
  }

  [Fact(DisplayName = "It should add a new content locale.")]
  public async Task Given_MissingLocale_When_SaveLocale_Then_Added()
  {
    SaveContentLocalePayload payload = new("architecture-propre")
    {
      DisplayName = " Architecture propre ",
      Description = "  Version française.  "
    };

    ContentDto content = await _contentService.SaveLocaleAsync(_article.EntityId, _french.EntityId.ToString(), payload);

    Assert.Equal(3, content.Version);
    Assert.Equal(2, content.Locales.Count);
    ContentLocaleDto locale = Assert.Single(content.Locales, x => x.Language?.Id == _french.EntityId);
    Assert.Equal("architecture-propre", locale.UniqueName);
    Assert.Equal("Architecture propre", locale.DisplayName);
    Assert.Equal("Version française.", locale.Description);

    Content? persisted = await _contentRepository.LoadAsync(_article.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.HasLocale(_french.Id));
  }

  [Fact(DisplayName = "It should replace an existing content locale.")]
  public async Task Given_Locale_When_SaveLocale_Then_Replaced()
  {
    SaveContentLocalePayload payload = new("clean-architecture")
    {
      DisplayName = " Clean Architecture ",
      Description = "  English locale.  "
    };

    ContentDto content = await _contentService.SaveLocaleAsync(_article.EntityId, $" {_english.Locale.Code} ", payload);

    ContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(_english.EntityId, locale.Language?.Id);
    Assert.Equal("clean-architecture", locale.UniqueName);
    Assert.Equal("Clean Architecture", locale.DisplayName);
    Assert.Equal("English locale.", locale.Description);
    Assert.Equal(_article.Invariant.UniqueName.Value, content.Invariant.UniqueName);

    Content? persisted = await _contentRepository.LoadAsync(_article.Id);
    Assert.NotNull(persisted);
    Assert.Equal("clean-architecture", persisted.FindLocale(_english.Id).UniqueName.Value);
  }

  [Fact(DisplayName = "It should delete an existing content.")]
  public async Task Given_Exist_When_Delete_Then_Deleted()
  {
    ContentDto content = await _contentService.DeleteAsync(_article.EntityId);
    Assert.Equal(_article.EntityId, content.Id);
    Assert.Equal(_article.Invariant.UniqueName.Value, content.Invariant.UniqueName);

    Assert.Null(await _contentService.ReadAsync(_article.EntityId));

    Content? persisted = await _contentRepository.LoadAsync(_article.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.IsDeleted);
  }

  [Fact(DisplayName = "It should remove an existing content locale.")]
  public async Task Given_Locale_When_Delete_Then_Removed()
  {
    ContentDto content = await _contentService.DeleteAsync(_article.EntityId, $" {_english.Locale.Code} ");
    Assert.Equal(_article.EntityId, content.Id);
    Assert.Empty(content.Locales);
    Assert.Equal(_article.Invariant.UniqueName.Value, content.Invariant.UniqueName);

    Content? persisted = await _contentRepository.LoadAsync(_article.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.HasLocale(_english.Id));
  }

  [Fact(DisplayName = "It should return the correct content when found by id.")]
  public async Task Given_Id_When_Read_Then_Found()
  {
    ContentDto? content = await _contentService.ReadAsync(_article.EntityId);
    Assert.NotNull(content);
    AssertContent(content, _article.EntityId, _articleType, version: 2, uniqueName: _article.Invariant.UniqueName.Value, displayName: "The Clean Architecture", description: "An article about architecture.");
    ContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(_english.EntityId, locale.Language?.Id);
  }

  [Fact(DisplayName = "It should return null when the content was not found.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _contentService.ReadAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_ContentLocales_When_Search_Then_CorrectResults()
  {
    Content onion = CreateContent(_articleType, "onion-architecture", "Onion Architecture", "Onion.");
    Content hexagonal = CreateContent(_articleType, "hexagonal-architecture", "Hexagonal Architecture", "Hexagon.");
    hexagonal.SetLocale(_french, new ContentLocale(TestValues.UniqueName("architecture-hexagonale"), DisplayName.TryCreate("Architecture hexagonale")), Context.Timestamp, Context.Party);
    Content screaming = CreateContent(_articleType, "screaming-architecture", "Screaming Architecture", "Screaming.");
    await _contentRepository.SaveAsync([onion, hexagonal, screaming]);

    SearchContentLocalesPayload payload = new()
    {
      ContentTypeId = _articleType.EntityId,
      Ids = [_article.EntityId, onion.EntityId, hexagonal.EntityId, screaming.EntityId, _settings.EntityId],
      Search = new TextSearch(["architecture"], SearchMode.All),
      Sort = [new SortOption<ContentSort>(ContentSort.UniqueName, SortDirection.Descending)],
      Offset = 1,
      Limit = 1
    };
    SearchResults<ContentLocaleDto> results = await _contentService.SearchLocalesAsync(payload);
    Assert.Equal(4, results.Total);
    ContentLocaleDto invariant = Assert.Single(results.Items);
    Assert.Equal(screaming.EntityId, invariant.Content?.Id);
    Assert.Equal(_articleType.EntityId, invariant.Content?.ContentType.Id);
    Assert.Null(invariant.Language);
    Assert.Equal("screaming-architecture", invariant.UniqueName);

    payload = new()
    {
      ContentTypeId = _articleType.EntityId,
      LanguageId = _french.EntityId,
      Search = new TextSearch(["hexagonale"], SearchMode.All),
      Sort = [new SortOption<ContentSort>(ContentSort.DisplayName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 10
    };
    results = await _contentService.SearchLocalesAsync(payload);
    ContentLocaleDto locale = Assert.Single(results.Items);
    Assert.Equal(1, results.Total);
    Assert.Equal(hexagonal.EntityId, locale.Content?.Id);
    Assert.Equal(_french.EntityId, locale.Language?.Id);
    Assert.Equal("architecture-hexagonale", locale.UniqueName);
  }

  [Fact(DisplayName = "It should return an empty search result when no content locale matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<ContentLocaleDto> results = await _contentService.SearchLocalesAsync(new SearchContentLocalesPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should throw ContentUniqueNameAlreadyUsedException when creating content with a used invariant unique name.")]
  public async Task Given_InvariantUniqueNameConflict_When_Create_Then_ContentUniqueNameAlreadyUsedException()
  {
    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "SITE-SETTINGS");
    Guid id = Guid.NewGuid();

    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _contentService.CreateOrReplaceAsync(payload, id));
    AssertUniqueNameConflict(exception, id, _settings.EntityId, payload.UniqueName, languageId: null, _pageType.EntityId);
  }

  [Fact(DisplayName = "It should throw ContentUniqueNameAlreadyUsedException when creating content with a used locale unique name.")]
  public async Task Given_LocaleUniqueNameConflict_When_Create_Then_ContentUniqueNameAlreadyUsedException()
  {
    await _contentService.CreateOrReplaceAsync(
      new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, "article-root"),
      _article.EntityId);

    Guid id = Guid.NewGuid();
    CreateOrReplaceContentResult created = await _contentService.CreateOrReplaceAsync(
      new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, "other-article"), id);
    Assert.True(created.Created);

    string uniqueName = _article.FindLocale(_english.Id).UniqueName.Value;
    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _contentService.SaveLocaleAsync(id, _english.Locale.Code, new SaveContentLocalePayload(uniqueName)));
    AssertUniqueNameConflict(exception, id, _article.EntityId, uniqueName, _english.EntityId, _articleType.EntityId);
  }

  [Fact(DisplayName = "It should throw ContentUniqueNameAlreadyUsedException when saving a locale with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_SaveLocale_Then_ContentUniqueNameAlreadyUsedException()
  {
    Content other = CreateContent(_articleType, "other-article", "Other", "Other article.");
    await _contentRepository.SaveAsync(other);

    SaveContentLocalePayload payload = new(_article.FindLocale(_english.Id).UniqueName.Value);

    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _contentService.SaveLocaleAsync(other.EntityId, _english.Locale.Code, payload));
    AssertUniqueNameConflict(exception, other.EntityId, _article.EntityId, payload.UniqueName, _english.EntityId, _articleType.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the content type was not found.")]
  public async Task Given_MissingContentType_When_Create_Then_EntityNotFoundException()
  {
    CreateOrReplaceContentPayload payload = new("missing", "home");

    await Assert.ThrowsAsync<EntityNotFoundException>(() => _contentService.CreateOrReplaceAsync(payload));
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when deleting missing content.")]
  public async Task Given_NotExist_When_Delete_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(() => _contentService.DeleteAsync(Guid.NewGuid()));
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _contentService.SaveLocaleAsync(Guid.NewGuid(), _english.Locale.Code, new SaveContentLocalePayload("home")));
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the language was not found.")]
  public async Task Given_MissingLanguage_When_SaveLocale_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _contentService.SaveLocaleAsync(_article.EntityId, "de", new SaveContentLocalePayload("clean-architecture")));
  }

  [Fact(DisplayName = "It should not return a content from another realm.")]
  public async Task Given_OtherRealmContent_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Content foreign = await SaveContentInRealmAsync(otherRealm, "foreign");

    Assert.Null(await _contentService.ReadAsync(foreign.EntityId));

    SearchResults<ContentLocaleDto> results = await _contentService.SearchLocalesAsync(new SearchContentLocalesPayload { Limit = 20 });
    Assert.DoesNotContain(results.Items, item => item.Content?.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating content from another realm.")]
  public async Task Given_OtherRealmContent_When_SaveLocale_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Content foreign = await SaveContentInRealmAsync(otherRealm, "foreign");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _contentService.SaveLocaleAsync(foreign.EntityId, "en", new SaveContentLocalePayload("hijacked")));

    await UseRealmAsync(otherRealm);
    Content? persisted = await _contentRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("foreign", persisted.Invariant.UniqueName.Value);
  }

  [Fact(DisplayName = "It should create content when the same unique name exists in another realm.")]
  public async Task Given_SameUniqueNameInOtherRealm_When_Create_Then_Created()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    await SaveContentInRealmAsync(otherRealm, "shared");

    ContentType page = CreateContentType("shared-page", "Shared Page", "Shared.", isInvariant: true);
    await _contentTypeRepository.SaveAsync(page);

    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(page.UniqueName.Value, "shared"))).Content;
    Assert.Equal("shared", content.Invariant.UniqueName);
  }

  [Fact(DisplayName = "It should create content when the same unique name exists on another content type.")]
  public async Task Given_SameUniqueNameOnOtherType_When_Create_Then_Created()
  {
    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, _article.Invariant.UniqueName.Value))).Content;
    Assert.Equal(_article.Invariant.UniqueName.Value, content.Invariant.UniqueName);
    Assert.Equal(_pageType.EntityId, content.ContentType.Id);
  }

  [Fact(DisplayName = "It should allow reusing a unique name after the locale was removed.")]
  public async Task Given_RemovedLocale_When_Create_Then_Created()
  {
    await _contentService.SaveLocaleAsync(_article.EntityId, _french.Locale.Code, new SaveContentLocalePayload("architecture-propre"));
    await _contentService.DeleteAsync(_article.EntityId, _french.Locale.Code);

    CreateOrReplaceContentResult created = await _contentService.CreateOrReplaceAsync(
      new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, "architecture-propre"));
    Assert.True(created.Created);
    ContentDto content = await _contentService.SaveLocaleAsync(
      created.Content.Id,
      _english.Locale.Code,
      new SaveContentLocalePayload("architecture-propre"));
    Assert.Equal("architecture-propre", content.Invariant.UniqueName);
    Assert.Equal("architecture-propre", Assert.Single(content.Locales).UniqueName);
  }

  private ContentType CreateContentType(string uniqueName, string displayName, string description, bool isInvariant)
  {
    return new ContentTypeBuilder()
      .WithRealm(Context.Realm!)
      .WithUniqueName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithDisplayName(displayName)
      .WithDescription(description)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private Language CreateLanguage(string locale, bool isDefault = false)
  {
    return new Language(LanguageId.NewId(Context.RealmId), new Locale(locale), isDefault, Context.Timestamp, Context.Party);
  }

  private Content CreateContent(ContentType contentType, string uniqueName, string displayName, string description, Language? language = null)
  {
    return new ContentBuilder()
      .WithContentType(contentType)
      .WithLanguage(language)
      .WithUniqueName(uniqueName)
      .WithDisplayName(displayName)
      .WithDescription(description)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private void AssertContent(
    ContentDto content,
    Guid id,
    ContentType contentType,
    long version,
    string uniqueName,
    string? displayName,
    string? description)
  {
    Assert.Equal(id, content.Id);
    Assert.Equal(version, content.Version);
    Assert.Equal(Context.Realm?.Id.ToGuid(), content.Realm?.Id);
    Assert.Equal(contentType.EntityId, content.ContentType.Id);
    Assert.Equal(contentType.UniqueName.Value, content.ContentType.UniqueName);
    Assert.Equal(uniqueName, content.Invariant.UniqueName);
    Assert.Equal(displayName, content.Invariant.DisplayName);
    Assert.Equal(description, content.Invariant.Description);
    AssertActor(content.CreatedBy);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), content.CreatedOn, TimeSpan.FromSeconds(10));
    AssertActor(content.UpdatedBy);
    Assert.Equal(DateTime.UtcNow, content.UpdatedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
  }

  private void AssertUniqueNameConflict(
    ContentUniqueNameAlreadyUsedException exception,
    Guid contentId,
    Guid conflictId,
    string uniqueName,
    Guid? languageId,
    Guid contentTypeId)
  {
    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(contentTypeId, exception.Data["ContentTypeId"]);
    Assert.Equal(contentId, exception.Data["ContentId"]);
    Assert.Equal(ContentStatus.Latest, exception.Data["ContentStatus"]);
    Assert.Equal(languageId, exception.Data["LanguageId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(uniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(ContentLocale.UniqueName), exception.Data["PropertyName"]);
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

  private async Task<Content> SaveContentInRealmAsync(Realm realm, string uniqueName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    ContentType contentType = CreateContentType("foreign-page", "Foreign", "Foreign page.", isInvariant: true);
    await _contentTypeRepository.SaveAsync(contentType);
    Content content = CreateContent(contentType, uniqueName, "Foreign", "Foreign content.");
    await _contentRepository.SaveAsync(content);

    await UseRealmAsync(original);
    return content;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
