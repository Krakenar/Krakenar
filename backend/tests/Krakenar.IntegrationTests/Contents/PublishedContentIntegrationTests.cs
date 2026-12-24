using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Encryption;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class PublishedContentIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPublishedContentService _publishedContentService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private ContentType _articleType = null!;
  private ContentType _pageType = null!;
  private Language _english = null!;
  private Language _french = null!;

  public PublishedContentIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _fieldTypeRepository = ServiceProvider.GetRequiredService<IFieldTypeRepository>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _publishedContentService = ServiceProvider.GetRequiredService<IPublishedContentService>();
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

    _articleType = CreateContentType("article", isInvariant: false);
    _pageType = CreateContentType("page", isInvariant: true);
    await _contentTypeRepository.SaveAsync([_articleType, _pageType]);
  }

  [Fact(DisplayName = "It should return the published invariant content.")]
  public async Task Given_PublishedInvariant_When_Read_Then_PublishedContentReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about")
    {
      DisplayName = " About ",
      Description = "  The about page.  "
    })).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    Assert.Equal(published.Id, content.Id);
    AssertPublishedContentType(content.ContentType, _pageType);
    Assert.Empty(content.Locales);
    AssertPublishedLocale(content.Invariant, "about", "About", "The about page.", published.Version);
    Assert.Null(content.Invariant!.Language);
    Assert.Null(content.Invariant.Content);
    PublishedContentEntity persisted = Assert.Single(await LoadPublishedContentsAsync(published.Id));
    Assert.Null(persisted.LanguageId);
    Assert.Equal("about", persisted.UniqueName);
    Assert.Equal(published.Version, persisted.Version);
  }

  [Fact(DisplayName = "It should return the published content-type field definitions.")]
  public async Task Given_ContentTypeFields_When_Read_Then_PublishedFieldsReturned()
  {
    (FieldType titleType, FieldType featuredType, FieldDefinition title, FieldDefinition featured) = await AddPageFieldsAsync();
    ContentDto published = await PublishPageAsync("about", "About", "The about page.");

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    AssertPublishedContentType(content.ContentType, _pageType);
    AssertPublishedFields(content.ContentType, titleType, featuredType, title, featured);
  }

  [Fact(DisplayName = "It should return the published invariant and locales.")]
  public async Task Given_PublishedLocales_When_Read_Then_InvariantAndLocalesReturned()
  {
    ContentDto created = await CreateArticleAsync("clean-architecture", "The Clean Architecture", "An article.");
    await _contentService.SaveLocaleAsync(created.Id, _french.Locale.Code, new SaveContentLocalePayload("architecture-propre")
    {
      DisplayName = "Architecture propre",
      Description = "Un article."
    });
    ContentDto published = await _contentService.PublishAsync(created.Id);

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    Assert.Equal(published.Id, content.Id);
    AssertPublishedContentType(content.ContentType, _articleType);
    Assert.NotNull(content.Invariant);
    Assert.Equal("clean-architecture", content.Invariant.UniqueName);
    Assert.Equal("The Clean Architecture", content.Invariant.DisplayName);
    Assert.Equal("An article.", content.Invariant.Description);
    Assert.Null(content.Invariant.Language);
    Assert.Equal(2, content.Locales.Count);
    PublishedContentLocaleDto english = Assert.Single(content.Locales, locale => locale.UniqueName == "clean-architecture" && locale.DisplayName == "The Clean Architecture");
    PublishedContentLocaleDto french = Assert.Single(content.Locales, locale => locale.UniqueName == "architecture-propre" && locale.DisplayName == "Architecture propre" && locale.Description == "Un article.");
    AssertPublishedLanguage(english.Language, _english);
    AssertPublishedLanguage(french.Language, _french);

    PublishedContentEntity[] persisted = await LoadPublishedContentsAsync(published.Id);
    Assert.Equal(3, persisted.Length);
    AssertPublishedLocale(content.Invariant, persisted.Single(x => x.LanguageId is null));
    foreach (PublishedContentLocaleDto locale in content.Locales)
    {
      PublishedContentEntity row = Assert.Single(persisted, x => x.LanguageId is not null && x.UniqueName == locale.UniqueName);
      AssertPublishedLocale(locale, row);
    }
  }

  [Fact(DisplayName = "It should return only the published locale when the invariant is unpublished.")]
  public async Task Given_PublishedLocale_When_Read_Then_NullInvariantReturned()
  {
    ContentDto created = await CreateArticleAsync("hexagonal", "Hexagonal", "Ports and adapters.");
    ContentDto published = await _contentService.PublishAsync(created.Id, _english.Locale.Code);

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    Assert.Equal(published.Id, content.Id);
    AssertPublishedContentType(content.ContentType, _articleType);
    Assert.Null(content.Invariant);
    PublishedContentLocaleDto locale = Assert.Single(content.Locales);
    PublishedContentEntity persisted = Assert.Single(await LoadPublishedContentsAsync(published.Id));
    Assert.NotNull(persisted.LanguageId);
    AssertPublishedLocale(locale, persisted);
    Assert.Equal("hexagonal", locale.UniqueName);
    Assert.Equal("Hexagonal", locale.DisplayName);
    Assert.Equal("Ports and adapters.", locale.Description);
    AssertPublishedLanguage(locale.Language, _english);
    Assert.Null(locale.Content);
  }

  [Fact(DisplayName = "It should return the published content when found by invariant key.")]
  public async Task Given_InvariantKey_When_Read_Then_PublishedContentReturned()
  {
    ContentDto published = await PublishPageAsync("about", "About", "The about page.");

    PublishedContentDto? byName = await _publishedContentService.ReadAsync(key: new PublishedContentKey("PAGE", "ABOUT", Language: null));
    PublishedContentDto? byId = await _publishedContentService.ReadAsync(key: new PublishedContentKey(_pageType.EntityId.ToString(), "about", "invariant"));

    Assert.NotNull(byName);
    Assert.Equal(published.Id, byName.Id);
    AssertPublishedLocale(byName.Invariant, "about", "About", "The about page.", published.Version);
    Assert.NotNull(byId);
    Assert.Equal(published.Id, byId.Id);
    Assert.Equal("about", Assert.Single(await LoadPublishedContentsAsync(published.Id)).UniqueName);
  }

  [Fact(DisplayName = "It should return the published content when found by locale key.")]
  public async Task Given_LocaleKey_When_Read_Then_PublishedContentReturned()
  {
    ContentDto created = await CreateArticleAsync("clean-architecture", "The Clean Architecture", "An article.");
    await _contentService.SaveLocaleAsync(created.Id, _french.Locale.Code, new SaveContentLocalePayload("architecture-propre")
    {
      DisplayName = "Architecture propre",
      Description = "Un article."
    });
    ContentDto published = await _contentService.PublishAsync(created.Id);

    PublishedContentDto? byCode = await _publishedContentService.ReadAsync(key: new PublishedContentKey("article", "ARCHITECTURE-PROPRE", "FR"));
    PublishedContentDto? byLanguageId = await _publishedContentService.ReadAsync(key: new PublishedContentKey(_articleType.EntityId.ToString(), "architecture-propre", _french.EntityId.ToString()));

    Assert.NotNull(byCode);
    Assert.Equal(published.Id, byCode.Id);
    Assert.Equal("clean-architecture", byCode.Invariant?.UniqueName);
    Assert.Equal(2, byCode.Locales.Count);
    Assert.Contains(byCode.Locales, locale => locale.UniqueName == "architecture-propre");
    Assert.NotNull(byLanguageId);
    Assert.Equal(published.Id, byLanguageId.Id);
    Assert.Equal(3, (await LoadPublishedContentsAsync(published.Id)).Length);
  }

  [Fact(DisplayName = "It should return the published content when the identifier and the key select it.")]
  public async Task Given_IdAndKey_When_Read_Then_PublishedContentReturned()
  {
    ContentDto published = await PublishPageAsync("about", "About", "The about page.");

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id, new PublishedContentKey("page", "about", Language: null));

    Assert.NotNull(content);
    Assert.Equal(published.Id, content.Id);
    Assert.Equal("about", content.Invariant?.UniqueName);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when the identifier and the key select different published contents.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    ContentDto about = await PublishPageAsync("about", "About", "The about page.");
    ContentDto home = await PublishPageAsync("home", "Home", "The home page.");

    TooManyResultsException<PublishedContentDto> exception = await Assert.ThrowsAsync<TooManyResultsException<PublishedContentDto>>(
      () => _publishedContentService.ReadAsync(about.Id, new PublishedContentKey("page", "home", Language: null)));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
    Assert.Equal(home.Id, (await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "home", Language: null)))!.Id);
  }

  [Fact(DisplayName = "It should return null when the published content key does not exist.")]
  public async Task Given_MissingKey_When_Read_Then_NullReturned()
  {
    await PublishPageAsync("about", "About", "The about page.");

    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "missing", Language: null)));
    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("missing-type", "about", Language: null)));
    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("article", "about", "de")));
    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "about", "en")));
  }

  [Fact(DisplayName = "It should return null when the content is still a draft.")]
  public async Task Given_Draft_When_Read_Then_NullReturned()
  {
    ContentDto draft = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "draft"))).Content;

    Assert.Null(await _publishedContentService.ReadAsync(draft.Id));
    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "draft", Language: null)));
    Assert.Empty(await LoadPublishedContentsAsync(draft.Id));
  }

  [Fact(DisplayName = "It should return null when the published content does not exist.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _publishedContentService.ReadAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should keep the published snapshot after the draft is edited.")]
  public async Task Given_EditedPublishedContent_When_Read_Then_PublishedSnapshotReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about")
    {
      DisplayName = "About",
      Description = "The about page."
    })).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about-us")
    {
      DisplayName = "About Us",
      Description = "Updated."
    }, published.Id);

    PublishedContentDto? byId = await _publishedContentService.ReadAsync(published.Id);
    PublishedContentDto? byPublishedKey = await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "about", Language: null));
    PublishedContentDto? byDraftKey = await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "about-us", Language: null));

    Assert.NotNull(byId);
    AssertPublishedLocale(byId.Invariant, "about", "About", "The about page.", published.Version);
    Assert.NotNull(byPublishedKey);
    Assert.Equal(published.Id, byPublishedKey.Id);
    Assert.Equal("about", byPublishedKey.Invariant?.UniqueName);
    Assert.Null(byDraftKey);
    Assert.Equal("about", Assert.Single(await LoadPublishedContentsAsync(published.Id)).UniqueName);
  }

  [Fact(DisplayName = "It should return null after the content is unpublished.")]
  public async Task Given_UnpublishedContent_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "jobs"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    await _contentService.UnpublishAsync(published.Id);

    Assert.Null(await _publishedContentService.ReadAsync(published.Id));
    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "jobs", Language: null)));
    Assert.Empty(await LoadPublishedContentsAsync(published.Id));
  }

  [Fact(DisplayName = "It should return null after the published content is deleted.")]
  public async Task Given_DeletedContent_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "gone"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    await _contentService.DeleteAsync(published.Id);

    Assert.Null(await _publishedContentService.ReadAsync(published.Id));
    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "gone", Language: null)));
    Assert.Empty(await LoadPublishedContentsAsync(published.Id));
  }

  [Fact(DisplayName = "It should ignore published content from another realm.")]
  public async Task Given_OtherRealmContent_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "local"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);

    Realm original = Context.Realm!;
    Realm otherRealm = await CreateRealmAsync("other");
    await UseRealmAsync(otherRealm);
    ContentType foreignType = CreateContentType("page", isInvariant: true);
    await _contentTypeRepository.SaveAsync(foreignType);
    ContentDto foreign = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(foreignType.UniqueName.Value, "local"))).Content;
    ContentDto foreignPublished = await _contentService.PublishAsync(foreign.Id);

    PublishedContentDto? hiddenById = await _publishedContentService.ReadAsync(published.Id);
    PublishedContentDto? visibleById = await _publishedContentService.ReadAsync(foreignPublished.Id);
    PublishedContentDto? visibleByKey = await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "local", Language: null));
    await UseRealmAsync(original);
    PublishedContentDto? restoredById = await _publishedContentService.ReadAsync(published.Id);
    PublishedContentDto? restoredByKey = await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "local", Language: null));

    Assert.Null(hiddenById);
    Assert.NotNull(visibleById);
    Assert.Equal(foreignPublished.Id, visibleById.Id);
    Assert.NotNull(visibleByKey);
    Assert.Equal(foreignPublished.Id, visibleByKey.Id);
    Assert.NotNull(restoredById);
    Assert.Equal(published.Id, restoredById.Id);
    Assert.Equal("local", restoredById.Invariant?.UniqueName);
    Assert.NotNull(restoredByKey);
    Assert.Equal(published.Id, restoredByKey.Id);
  }

  [Fact(DisplayName = "It should return null when no realm is selected.")]
  public async Task Given_PlatformContext_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "platform"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    Context.Realm = null;
    Context.RealmRowId = null;

    Assert.Null(await _publishedContentService.ReadAsync(published.Id));
    Assert.Null(await _publishedContentService.ReadAsync(key: new PublishedContentKey("page", "platform", Language: null)));
  }

  [Fact(DisplayName = "It should return the correct published content search results.")]
  public async Task Given_PublishedContents_When_Search_Then_CorrectResults()
  {
    ContentDto about = await PublishPageAsync("about-guide", "About Guide", "The about page.");
    ContentDto contact = await PublishPageAsync("contact-guide", "Contact Guide", "The contact page.");
    ContentDto home = await PublishPageAsync("home-guide", "Home Guide", "The home page.");
    await PublishPageAsync("jobs", "Jobs", "Open positions.");
    ContentDto draft = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "draft-guide")
    {
      DisplayName = "Draft Guide"
    })).Content;

    SearchPublishedContentsPayload payload = new()
    {
      ContentTypeId = _pageType.EntityId,
      Ids = [about.Id, contact.Id, home.Id, draft.Id],
      Search = new TextSearch(["guide"], SearchMode.All),
      Sort = [new SortOption<PublishedContentSort>(PublishedContentSort.UniqueName, SortDirection.Descending)],
      Offset = 1,
      Limit = 1
    };
    SearchResults<PublishedContentLocaleDto> results = await _publishedContentService.SearchAsync(payload);

    Assert.Equal(3, results.Total);
    PublishedContentLocaleDto locale = Assert.Single(results.Items);
    Assert.Equal("contact-guide", locale.UniqueName);
    Assert.Equal("Contact Guide", locale.DisplayName);
    Assert.Equal("The contact page.", locale.Description);
    Assert.Equal(contact.Version, locale.Version);
    Assert.Equal(ActorType.User, locale.PublishedBy.Type);
    Assert.Equal("admin", locale.PublishedBy.DisplayName);
    Assert.Equal(DateTime.UtcNow, locale.PublishedOn, TimeSpan.FromSeconds(10));
    Assert.Null(locale.Language);
    Assert.NotNull(locale.Content);
    Assert.Equal(contact.Id, locale.Content.Id);
    AssertPublishedContentType(locale.Content.ContentType, _pageType);
    Assert.Null(locale.Content.Invariant);
    Assert.Empty(locale.Content.Locales);
    Assert.Equal(3, await _database.PublishedContents.AsNoTracking().CountAsync(x => x.ContentType!.Id == _pageType.EntityId && payload.Ids.Contains(x.Content!.Id)));
  }

  [Fact(DisplayName = "It should return the published content-type field definitions in search results.")]
  public async Task Given_ContentTypeFields_When_Search_Then_PublishedFieldsReturned()
  {
    (FieldType titleType, FieldType featuredType, FieldDefinition title, FieldDefinition featured) = await AddPageFieldsAsync();
    ContentDto published = await PublishPageAsync("about", "About", "The about page.");

    SearchResults<PublishedContentLocaleDto> results = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload
    {
      ContentTypeId = _pageType.EntityId,
      Limit = 10
    });

    PublishedContentLocaleDto locale = Assert.Single(results.Items);
    Assert.Equal(published.Id, locale.Content?.Id);
    Assert.NotNull(locale.Content);
    AssertPublishedContentType(locale.Content.ContentType, _pageType);
    AssertPublishedFields(locale.Content.ContentType, titleType, featuredType, title, featured);
  }

  [Fact(DisplayName = "It should search published locales for the specified language.")]
  public async Task Given_Language_When_Search_Then_PublishedLocalesReturned()
  {
    ContentDto article = await CreateArticleAsync("clean-architecture", "The Clean Architecture", "An article.");
    await _contentService.SaveLocaleAsync(article.Id, _french.Locale.Code, new SaveContentLocalePayload("architecture-propre")
    {
      DisplayName = "Architecture propre",
      Description = "Un article."
    });
    await _contentService.PublishAsync(article.Id);

    SearchResults<PublishedContentLocaleDto> invariant = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload
    {
      ContentTypeId = _articleType.EntityId,
      Search = new TextSearch(["architecture"], SearchMode.All),
      Limit = 10
    });
    SearchResults<PublishedContentLocaleDto> french = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload
    {
      ContentTypeId = _articleType.EntityId,
      LanguageId = _french.EntityId,
      Search = new TextSearch(["propre"], SearchMode.All),
      Sort = [new SortOption<PublishedContentSort>(PublishedContentSort.DisplayName, SortDirection.Ascending)],
      Limit = 10
    });

    Assert.Equal(1, invariant.Total);
    PublishedContentLocaleDto invariantLocale = Assert.Single(invariant.Items);
    Assert.Equal("clean-architecture", invariantLocale.UniqueName);
    Assert.Null(invariantLocale.Language);
    Assert.NotNull(invariantLocale.Content);
    Assert.Equal(article.Id, invariantLocale.Content.Id);
    AssertPublishedContentType(invariantLocale.Content.ContentType, _articleType);
    Assert.Equal(1, french.Total);
    PublishedContentLocaleDto locale = Assert.Single(french.Items);
    Assert.Equal("architecture-propre", locale.UniqueName);
    Assert.Equal("Architecture propre", locale.DisplayName);
    Assert.Equal("Un article.", locale.Description);
    AssertPublishedLanguage(locale.Language, _french);
    Assert.NotNull(locale.Content);
    Assert.Equal(article.Id, locale.Content.Id);
    AssertPublishedContentType(locale.Content.ContentType, _articleType);
    Assert.Null(locale.Content.Invariant);
    Assert.Empty(locale.Content.Locales);
  }

  [Fact(DisplayName = "It should return an empty search result when no published content matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    await PublishPageAsync("about", "About", "The about page.");

    SearchResults<PublishedContentLocaleDto> results = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });

    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should return the total without items when the search limit is zero.")]
  public async Task Given_ZeroLimit_When_Search_Then_TotalReturned()
  {
    await PublishPageAsync("about", "About", "The about page.");
    await PublishPageAsync("home", "Home", "The home page.");

    SearchResults<PublishedContentLocaleDto> results = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload
    {
      ContentTypeId = _pageType.EntityId,
      Limit = 0
    });

    Assert.Equal(2, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should keep the published snapshot in search results after the draft is edited.")]
  public async Task Given_EditedPublishedContent_When_Search_Then_PublishedSnapshotReturned()
  {
    ContentDto published = await PublishPageAsync("about", "About", "The about page.");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about-us")
    {
      DisplayName = "About Us",
      Description = "Updated."
    }, published.Id);

    SearchResults<PublishedContentLocaleDto> publishedName = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload
    {
      Search = new TextSearch(["about"], SearchMode.All),
      Limit = 10
    });
    SearchResults<PublishedContentLocaleDto> draftName = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload
    {
      Search = new TextSearch(["about-us"], SearchMode.All),
      Limit = 10
    });

    Assert.Equal("about", Assert.Single(publishedName.Items).UniqueName);
    Assert.Equal(0, draftName.Total);
    Assert.Empty(draftName.Items);
  }

  [Fact(DisplayName = "It should ignore published content from another realm when searching.")]
  public async Task Given_OtherRealmContent_When_Search_Then_Excluded()
  {
    ContentDto local = await PublishPageAsync("local", "Local", "Local page.");

    Realm original = Context.Realm!;
    Realm otherRealm = await CreateRealmAsync("other");
    await UseRealmAsync(otherRealm);
    ContentType foreignType = CreateContentType("page", isInvariant: true);
    await _contentTypeRepository.SaveAsync(foreignType);
    ContentDto foreign = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(foreignType.UniqueName.Value, "foreign"))).Content;
    await _contentService.PublishAsync(foreign.Id);

    SearchResults<PublishedContentLocaleDto> foreignResults = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload { Limit = 10 });
    await UseRealmAsync(original);
    SearchResults<PublishedContentLocaleDto> localResults = await _publishedContentService.SearchAsync(new SearchPublishedContentsPayload { Limit = 10 });

    Assert.Equal("foreign", Assert.Single(foreignResults.Items).UniqueName);
    Assert.Equal(local.Id, (await _publishedContentService.ReadAsync(local.Id))!.Id);
    Assert.Equal("local", Assert.Single(localResults.Items).UniqueName);
  }

  private async Task<ContentDto> PublishPageAsync(string uniqueName, string displayName, string description)
  {
    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, uniqueName)
    {
      DisplayName = displayName,
      Description = description
    })).Content;
    return await _contentService.PublishAsync(content.Id);
  }

  private async Task<ContentDto> CreateArticleAsync(string uniqueName, string displayName, string description)
  {
    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, uniqueName)
    {
      DisplayName = displayName,
      Description = description
    })).Content;
    return await _contentService.SaveLocaleAsync(content.Id, _english.Locale.Code, new SaveContentLocalePayload(uniqueName)
    {
      DisplayName = displayName,
      Description = description
    });
  }

  private ContentType CreateContentType(string uniqueName, bool isInvariant)
  {
    return new ContentTypeBuilder()
      .WithRealm(Context.Realm!)
      .WithUniqueName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private async Task<(FieldType TitleType, FieldType FeaturedType, FieldDefinition Title, FieldDefinition Featured)> AddPageFieldsAsync()
  {
    FieldType titleType = CreateFieldType("title-string", "Title String", "A string field.", new StringSettings(1, 80, null));
    FieldType featuredType = CreateFieldType("featured", "Featured", "A boolean field.", new BooleanSettings());
    await _fieldTypeRepository.SaveAsync([titleType, featuredType]);

    FieldDefinition title = new FieldDefinitionBuilder()
      .WithFieldTypeId(titleType.Id)
      .WithUniqueName("Title")
      .WithDisplayName("Title")
      .WithDescription("The page title.")
      .WithPlaceholder("Enter a title")
      .WithIsInvariant()
      .WithIsIndexed()
      .Build();
    FieldDefinition featured = new FieldDefinitionBuilder()
      .WithFieldTypeId(featuredType.Id)
      .WithUniqueName("Featured")
      .WithDisplayName("Featured")
      .WithIsInvariant()
      .Build();
    _pageType.SetField(title, Context.Timestamp, Context.Party);
    _pageType.SetField(featured, Context.Timestamp, Context.Party);
    await _contentTypeRepository.SaveAsync(_pageType);
    return (titleType, featuredType, title, featured);
  }

  private FieldType CreateFieldType(string uniqueName, string displayName, string description, FieldTypeSettings settings)
  {
    FieldType fieldType = new(
      FieldTypeId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, uniqueName),
      settings,
      Context.Timestamp,
      Context.Party);
    fieldType.Update(
      new Optional<DisplayName>(new DisplayName(displayName)),
      new Optional<Description>(new Description(description)),
      Context.Timestamp,
      Context.Party);
    return fieldType;
  }

  private Language CreateLanguage(string locale, bool isDefault = false)
  {
    return new Language(LanguageId.NewId(Context.RealmId), new Locale(locale), isDefault, Context.Timestamp, Context.Party);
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

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }

  private async Task<PublishedContentEntity[]> LoadPublishedContentsAsync(Guid contentId)
  {
    return await _database.PublishedContents.AsNoTracking()
      .Include(x => x.Content)
      .Include(x => x.Language)
      .Where(x => x.Content!.Id == contentId)
      .ToArrayAsync();
  }

  private static void AssertPublishedLocale(PublishedContentLocaleDto? locale, string uniqueName, string? displayName, string? description, long version)
  {
    Assert.NotNull(locale);
    Assert.Equal(uniqueName, locale.UniqueName);
    Assert.Equal(displayName, locale.DisplayName);
    Assert.Equal(description, locale.Description);
    Assert.Equal(version, locale.Version);
    Assert.Equal(ActorType.User, locale.PublishedBy.Type);
    Assert.Equal("admin", locale.PublishedBy.DisplayName);
    Assert.Equal(DateTime.UtcNow, locale.PublishedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertPublishedLocale(PublishedContentLocaleDto locale, PublishedContentEntity persisted)
  {
    Assert.Equal(persisted.UniqueName, locale.UniqueName);
    Assert.Equal(persisted.DisplayName, locale.DisplayName);
    Assert.Equal(persisted.Description, locale.Description);
    Assert.Equal(persisted.Version, locale.Version);
    Assert.Equal(ActorType.User, locale.PublishedBy.Type);
    Assert.Equal("admin", locale.PublishedBy.DisplayName);
    Assert.Equal(DateTime.UtcNow, locale.PublishedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertPublishedContentType(PublishedContentTypeDto dto, ContentType contentType)
  {
    Assert.Equal(contentType.EntityId, dto.Id);
    Assert.Equal(contentType.IsInvariant, dto.IsInvariant);
    Assert.Equal(contentType.UniqueName.Value, dto.UniqueName);
    Assert.Equal(contentType.DisplayName?.Value, dto.DisplayName);
    Assert.Equal(contentType.Description?.Value, dto.Description);
    Assert.Equal(contentType.Fields.Count, dto.FieldCount);
    Assert.Equal(contentType.Fields.Count, dto.Fields.Count);
  }

  private static void AssertPublishedFields(
    PublishedContentTypeDto dto,
    FieldType titleType,
    FieldType featuredType,
    FieldDefinition title,
    FieldDefinition featured)
  {
    Assert.Equal(2, dto.FieldCount);
    Assert.Equal(2, dto.Fields.Count);

    PublishedFieldDefinitionDto mappedTitle = dto.Fields[0];
    Assert.Equal(title.Id, mappedTitle.Id);
    Assert.Equal(0, mappedTitle.Order);
    Assert.Equal(title.UniqueName.Value, mappedTitle.UniqueName);
    Assert.Equal(title.DisplayName?.Value, mappedTitle.DisplayName);
    Assert.Equal(title.Description?.Value, mappedTitle.Description);
    Assert.Equal(title.Placeholder?.Value, mappedTitle.Placeholder);
    Assert.True(mappedTitle.IsInvariant);
    Assert.True(mappedTitle.IsIndexed);
    Assert.Equal(titleType.EntityId, mappedTitle.FieldType.Id);
    Assert.Equal(titleType.UniqueName.Value, mappedTitle.FieldType.UniqueName);
    Assert.Equal(titleType.DisplayName?.Value, mappedTitle.FieldType.DisplayName);
    Assert.Equal(DataType.String, mappedTitle.FieldType.DataType);
    Assert.Equal(1, mappedTitle.FieldType.String?.MinimumLength);
    Assert.Equal(80, mappedTitle.FieldType.String?.MaximumLength);

    PublishedFieldDefinitionDto mappedFeatured = dto.Fields[1];
    Assert.Equal(featured.Id, mappedFeatured.Id);
    Assert.Equal(1, mappedFeatured.Order);
    Assert.Equal(featured.UniqueName.Value, mappedFeatured.UniqueName);
    Assert.Equal(featuredType.EntityId, mappedFeatured.FieldType.Id);
    Assert.Equal(DataType.Boolean, mappedFeatured.FieldType.DataType);
    Assert.NotNull(mappedFeatured.FieldType.Boolean);
  }

  private static void AssertPublishedLanguage(PublishedLanguageDto? dto, Language language)
  {
    Assert.NotNull(dto);
    Assert.Equal(language.EntityId, dto.Id);
    Assert.Equal(language.IsDefault, dto.IsDefault);
    Assert.Equal(language.Locale.Code, dto.Locale.Code);
  }
}
