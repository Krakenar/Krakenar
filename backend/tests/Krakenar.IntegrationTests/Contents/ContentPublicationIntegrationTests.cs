using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Encryption;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.Serializers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class ContentPublicationIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly ILanguageRepository _languageRepository;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private FieldType _stringFieldType = null!;
  private ContentType _pageType = null!;
  private ContentType _articleType = null!;
  private Language _english = null!;
  private Language _french = null!;
  private FieldDefinition _pageTitle = null!;
  private FieldDefinition _pageSlug = null!;
  private FieldDefinition _articleTitle = null!;
  private FieldDefinition _articleSku = null!;
  private FieldDefinition _articleBody = null!;

  public ContentPublicationIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _fieldTypeRepository = ServiceProvider.GetRequiredService<IFieldTypeRepository>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _english = new Language(LanguageId.NewId(Context.RealmId), new Locale("en"), isDefault: true, Context.Timestamp, Context.Party);
    _french = new Language(LanguageId.NewId(Context.RealmId), new Locale("fr"), isDefault: false, Context.Timestamp, Context.Party);
    await _languageRepository.SaveAsync([_english, _french]);

    _stringFieldType = new(
      FieldTypeId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, "string"),
      new StringSettings(minimumLength: 1, maximumLength: 100),
      Context.Timestamp,
      Context.Party);
    await _fieldTypeRepository.SaveAsync(_stringFieldType);

    _pageType = CreateContentType("page", isInvariant: true);
    _pageTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true, isRequired: true, isIndexed: true);
    _pageSlug = CreateField(_stringFieldType.Id, "Slug", isInvariant: true, isIndexed: true, isUnique: true);
    _pageType.SetField(_pageTitle, Context.Timestamp, Context.Party);
    _pageType.SetField(_pageSlug, Context.Timestamp, Context.Party);

    _articleType = CreateContentType("article", isInvariant: false);
    _articleTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true, isRequired: true, isIndexed: true, isUnique: true);
    _articleSku = CreateField(_stringFieldType.Id, "Sku", isInvariant: false, isIndexed: true, isUnique: true);
    _articleBody = CreateField(_stringFieldType.Id, "Body", isInvariant: false, isIndexed: true);
    _articleType.SetField(_articleTitle, Context.Timestamp, Context.Party);
    _articleType.SetField(_articleSku, Context.Timestamp, Context.Party);
    _articleType.SetField(_articleBody, Context.Timestamp, Context.Party);

    await _contentTypeRepository.SaveAsync([_pageType, _articleType]);
  }

  [Fact(DisplayName = "It should persist PublishedContent and published indexes when an invariant content is published.")]
  public async Task Given_InvariantContent_When_Publish_Then_PublishedContentAndIndexesCreated()
  {
    ContentDto draft = await CreatePageAsync("home", "Home", "home");
    Assert.Empty(await LoadPublishedContentsAsync(draft.Id));
    Assert.DoesNotContain(await LoadFieldIndexesAsync(draft.Id), x => x.Status == ContentStatus.Published);

    ContentDto content = await _contentService.PublishAsync(draft.Id);

    AssertPublished(content.Invariant, content.Version);
    Assert.Equal("home", content.Invariant.UniqueName);
    Assert.Equal("Home", content.Invariant.FieldValues[_pageTitle.Id]);
    Assert.Equal("home", content.Invariant.FieldValues[_pageSlug.Id]);

    PublishedContentEntity published = Assert.Single(await LoadPublishedContentsAsync(content.Id));
    AssertPublishedContent(published, content.Invariant, languageId: null);
    Assert.Equal("Home", FieldValuesSerializer.Deserialize(published.FieldValues)[_pageTitle.Id]);
    Assert.Equal("home", FieldValuesSerializer.Deserialize(published.FieldValues)[_pageSlug.Id]);

    ContentLocaleEntity locale = Assert.Single(await LoadLocalesAsync(content.Id), x => x.LanguageId is null);
    Assert.True(locale.IsPublished);
    Assert.Equal(content.Version, locale.PublishedVersion);

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(content.Id);
    Assert.Equal(4, fieldIndices.Length);
    AssertIndexPair(fieldIndices, _pageTitle.Id, languageId: null, "Home");
    AssertIndexPair(fieldIndices, _pageSlug.Id, languageId: null, "home");

    UniqueIndexEntity[] uniqueIndices = await LoadUniqueIndexesAsync(content.Id);
    Assert.Equal(2, uniqueIndices.Length);
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Latest && x.Value == "home");
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.Value == "home");
  }

  [Fact(DisplayName = "It should publish the invariant and every locale when language is omitted.")]
  public async Task Given_LocalizedContent_When_PublishAll_Then_AllLocalesPublished()
  {
    ContentDto draft = await CreateArticleAsync("clean-architecture", "Clean Architecture", "SKU-EN", "English body.");
    await _contentService.SaveLocaleAsync(draft.Id, _french.Locale.Code, new SaveContentLocalePayload("architecture-propre")
    {
      DisplayName = "Architecture propre",
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-FR",
        [_articleBody.UniqueName.Value] = "Corps français."
      }
    });

    ContentDto content = await _contentService.PublishAsync(draft.Id);

    AssertPublished(content.Invariant);
    Assert.Equal(2, content.Locales.Count);
    Assert.All(content.Locales, locale => AssertPublished(locale));

    PublishedContentEntity[] published = await LoadPublishedContentsAsync(content.Id);
    Assert.Equal(3, published.Length);
    Assert.Contains(published, x => x.LanguageId is null && x.UniqueName == "clean-architecture");
    Assert.Contains(published, x => x.Language?.Id == _english.EntityId && x.UniqueName == "clean-architecture");
    Assert.Contains(published, x => x.Language?.Id == _french.EntityId && x.UniqueName == "architecture-propre");

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(content.Id);
    Assert.Equal(10, fieldIndices.Length);
    AssertIndexPair(fieldIndices, _articleTitle.Id, languageId: null, "Clean Architecture");
    AssertIndexPair(fieldIndices, _articleSku.Id, _english.EntityId, "SKU-EN");
    AssertIndexPair(fieldIndices, _articleBody.Id, _english.EntityId, "English body.");
    AssertIndexPair(fieldIndices, _articleSku.Id, _french.EntityId, "SKU-FR");
    AssertIndexPair(fieldIndices, _articleBody.Id, _french.EntityId, "Corps français.");

    UniqueIndexEntity[] uniqueIndices = await LoadUniqueIndexesAsync(content.Id);
    Assert.Equal(6, uniqueIndices.Length);
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.LanguageId is null && x.Value == "Clean Architecture");
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.Language?.Id == _english.EntityId && x.Value == "SKU-EN");
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.Language?.Id == _french.EntityId && x.Value == "SKU-FR");
  }

  [Fact(DisplayName = "It should publish only the invariant when language is invariant.")]
  public async Task Given_LocalizedContent_When_PublishInvariant_Then_LocalesUnpublished()
  {
    ContentDto draft = await CreateArticleAsync("onion", "Onion", "SKU-ONION", "Onion body.");

    ContentDto content = await _contentService.PublishAsync(draft.Id, "invariant");

    AssertPublished(content.Invariant, content.Version);
    ContentLocaleDto locale = Assert.Single(content.Locales);
    AssertUnpublished(locale);

    PublishedContentEntity published = Assert.Single(await LoadPublishedContentsAsync(content.Id));
    Assert.Null(published.LanguageId);
    Assert.Equal("onion", published.UniqueName);

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(content.Id);
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Published && x.LanguageId is null);
    Assert.DoesNotContain(fieldIndices, x => x.Status == ContentStatus.Published && x.LanguageId is not null);
  }

  [Fact(DisplayName = "It should publish only the specified locale.")]
  public async Task Given_LocalizedContent_When_PublishLocale_Then_OnlyLocalePublished()
  {
    ContentDto draft = await CreateArticleAsync("hexagonal", "Hexagonal", "SKU-HEX", "Hexagonal body.");

    ContentDto content = await _contentService.PublishAsync(draft.Id, $" {_english.Locale.Code} ");

    AssertUnpublished(content.Invariant);
    ContentLocaleDto locale = Assert.Single(content.Locales);
    AssertPublished(locale, content.Version);

    PublishedContentEntity published = Assert.Single(await LoadPublishedContentsAsync(content.Id));
    Assert.Equal(_english.EntityId, published.Language!.Id);
    Assert.Equal("SKU-HEX", FieldValuesSerializer.Deserialize(published.FieldValues)[_articleSku.Id]);

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(content.Id);
    Assert.DoesNotContain(fieldIndices, x => x.Status == ContentStatus.Published && x.LanguageId is null);
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Published && x.Language?.Id == _english.EntityId && x.String == "Hexagonal body.");
  }

  [Fact(DisplayName = "It should keep the published snapshot and published indexes when a published locale is edited.")]
  public async Task Given_PublishedContent_When_Edited_Then_PublishedSnapshotKept()
  {
    ContentDto published = await PublishPageAsync("about", "About", "about");
    long publishedVersion = published.Version;

    ContentDto edited = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about-us")
    {
      DisplayName = "About Us",
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "About Us",
        [_pageSlug.UniqueName.Value] = "about-us"
      }
    }, published.Id)).Content;

    Assert.Equal("about-us", edited.Invariant.UniqueName);
    Assert.True(edited.Invariant.IsPublished);
    Assert.Equal(publishedVersion, edited.Invariant.PublishedVersion);
    Assert.True(edited.Version > publishedVersion);

    PublishedContentEntity snapshot = Assert.Single(await LoadPublishedContentsAsync(edited.Id));
    Assert.Equal("about", snapshot.UniqueName);
    Assert.Equal("About", snapshot.DisplayName);
    Assert.Equal(publishedVersion, snapshot.Version);
    Assert.Equal("About", FieldValuesSerializer.Deserialize(snapshot.FieldValues)[_pageTitle.Id]);
    Assert.Equal("about", FieldValuesSerializer.Deserialize(snapshot.FieldValues)[_pageSlug.Id]);

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(edited.Id);
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Latest && x.FieldDefinition!.Id == _pageTitle.Id && x.String == "About Us");
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Published && x.FieldDefinition!.Id == _pageTitle.Id && x.String == "About");
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Latest && x.FieldDefinition!.Id == _pageSlug.Id && x.String == "about-us");
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Published && x.FieldDefinition!.Id == _pageSlug.Id && x.String == "about");

    UniqueIndexEntity[] uniqueIndices = await LoadUniqueIndexesAsync(edited.Id);
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Latest && x.Value == "about-us");
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.Value == "about");
  }

  [Fact(DisplayName = "It should update PublishedContent and published indexes when a published locale is republished.")]
  public async Task Given_EditedPublishedContent_When_Republish_Then_PublishedSnapshotAndIndexesUpdated()
  {
    ContentDto published = await PublishPageAsync("careers", "Careers", "careers");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "jobs")
    {
      DisplayName = "Jobs",
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "Jobs",
        [_pageSlug.UniqueName.Value] = "jobs"
      }
    }, published.Id);

    ContentDto republished = await _contentService.PublishAsync(published.Id, "INVARIANT");

    AssertPublished(republished.Invariant, republished.Version);
    Assert.Equal("jobs", republished.Invariant.UniqueName);

    PublishedContentEntity snapshot = Assert.Single(await LoadPublishedContentsAsync(republished.Id));
    AssertPublishedContent(snapshot, republished.Invariant, languageId: null);
    Assert.Equal("Jobs", FieldValuesSerializer.Deserialize(snapshot.FieldValues)[_pageTitle.Id]);
    Assert.Equal("jobs", FieldValuesSerializer.Deserialize(snapshot.FieldValues)[_pageSlug.Id]);

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(republished.Id);
    Assert.Equal(4, fieldIndices.Length);
    AssertIndexPair(fieldIndices, _pageTitle.Id, languageId: null, "Jobs");
    AssertIndexPair(fieldIndices, _pageSlug.Id, languageId: null, "jobs");

    UniqueIndexEntity[] uniqueIndices = await LoadUniqueIndexesAsync(republished.Id);
    Assert.Equal(2, uniqueIndices.Length);
    Assert.All(uniqueIndices, index => Assert.Equal("jobs", index.Value));
  }

  [Fact(DisplayName = "It should remove published indexes when a unique field is cleared and republished.")]
  public async Task Given_PublishedUniqueField_When_ClearedAndRepublished_Then_PublishedUniqueIndexRemoved()
  {
    ContentDto published = await PublishPageAsync("contact", "Contact", "contact");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "contact")
    {
      FieldValues = { [_pageTitle.UniqueName.Value] = "Contact" }
    }, published.Id);

    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Status == ContentStatus.Published && x.Value == "contact");

    await _contentService.PublishAsync(published.Id);

    Assert.Empty(await LoadUniqueIndexesAsync(published.Id));
    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(published.Id);
    Assert.Equal(2, fieldIndices.Length);
    Assert.All(fieldIndices, index => Assert.Equal(_pageTitle.Id, index.FieldDefinition!.Id));
    PublishedContentEntity snapshot = Assert.Single(await LoadPublishedContentsAsync(published.Id));
    Assert.False(FieldValuesSerializer.Deserialize(snapshot.FieldValues).ContainsKey(_pageSlug.Id));
  }

  [Fact(DisplayName = "It should delete PublishedContent and published indexes when content is unpublished.")]
  public async Task Given_PublishedContent_When_Unpublish_Then_PublishedContentAndIndexesRemoved()
  {
    ContentDto published = await PublishArticleAsync("ddd", "DDD", "SKU-DDD", "Domain body.");
    await _contentService.SaveLocaleAsync(published.Id, _french.Locale.Code, new SaveContentLocalePayload("conception-domaine")
    {
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-DDD-FR",
        [_articleBody.UniqueName.Value] = "Corps domaine."
      }
    });
    await _contentService.PublishAsync(published.Id);

    PublishedContentEntity[] publishedBefore = await LoadPublishedContentsAsync(published.Id);
    Assert.Equal(3, publishedBefore.Length);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Status == ContentStatus.Latest);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Status == ContentStatus.Published);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Status == ContentStatus.Latest);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Status == ContentStatus.Published);
    Assert.All(await LoadLocalesAsync(published.Id), locale => Assert.True(locale.IsPublished));

    ContentDto unpublished = await _contentService.UnpublishAsync(published.Id);

    AssertUnpublished(unpublished.Invariant);
    Assert.All(unpublished.Locales, AssertUnpublished);
    Assert.Empty(await LoadPublishedContentsAsync(unpublished.Id));
    Assert.Empty(await _database.PublishedContents.AsNoTracking().Where(x => x.Content!.Id == unpublished.Id).ToArrayAsync());

    ContentLocaleEntity[] locales = await LoadLocalesAsync(unpublished.Id);
    Assert.Equal(3, locales.Length);
    Assert.All(locales, locale =>
    {
      Assert.False(locale.IsPublished);
      Assert.Null(locale.PublishedVersion);
      Assert.Null(locale.PublishedBy);
      Assert.Null(locale.PublishedOn);
    });

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(unpublished.Id);
    Assert.NotEmpty(fieldIndices);
    Assert.All(fieldIndices, index => Assert.Equal(ContentStatus.Latest, index.Status));
    UniqueIndexEntity[] uniqueIndices = await LoadUniqueIndexesAsync(unpublished.Id);
    Assert.NotEmpty(uniqueIndices);
    Assert.All(uniqueIndices, index => Assert.Equal(ContentStatus.Latest, index.Status));
  }

  [Fact(DisplayName = "It should unpublish only the invariant when language is invariant.")]
  public async Task Given_FullyPublishedContent_When_UnpublishInvariant_Then_LocalesRemainPublished()
  {
    ContentDto published = await PublishArticleAsync("cqrs", "CQRS", "SKU-CQRS", "CQRS body.");
    Assert.Equal(2, (await LoadPublishedContentsAsync(published.Id)).Length);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Status == ContentStatus.Published && x.LanguageId is null);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Status == ContentStatus.Published && x.LanguageId is null);

    ContentDto content = await _contentService.UnpublishAsync(published.Id, "  invariant  ");

    AssertUnpublished(content.Invariant);
    AssertPublished(Assert.Single(content.Locales));

    PublishedContentEntity remaining = Assert.Single(await LoadPublishedContentsAsync(content.Id));
    Assert.Equal(_english.EntityId, remaining.Language!.Id);

    ContentLocaleEntity[] locales = await LoadLocalesAsync(content.Id);
    ContentLocaleEntity invariant = Assert.Single(locales, x => x.LanguageId is null);
    Assert.False(invariant.IsPublished);
    Assert.Null(invariant.PublishedVersion);
    ContentLocaleEntity locale = Assert.Single(locales, x => x.Language?.Id == _english.EntityId);
    Assert.True(locale.IsPublished);

    Assert.DoesNotContain(await LoadFieldIndexesAsync(content.Id), x => x.Status == ContentStatus.Published && x.LanguageId is null);
    Assert.Contains(await LoadFieldIndexesAsync(content.Id), x => x.Status == ContentStatus.Latest && x.LanguageId is null);
    Assert.Contains(await LoadFieldIndexesAsync(content.Id), x => x.Status == ContentStatus.Published && x.Language?.Id == _english.EntityId);
    Assert.DoesNotContain(await LoadUniqueIndexesAsync(content.Id), x => x.Status == ContentStatus.Published && x.LanguageId is null);
    Assert.Contains(await LoadUniqueIndexesAsync(content.Id), x => x.Status == ContentStatus.Latest && x.LanguageId is null);
    Assert.Contains(await LoadUniqueIndexesAsync(content.Id), x => x.Status == ContentStatus.Published && x.Language?.Id == _english.EntityId);
  }

  [Fact(DisplayName = "It should unpublish only the specified locale.")]
  public async Task Given_FullyPublishedContent_When_UnpublishLocale_Then_InvariantRemainsPublished()
  {
    ContentDto published = await PublishArticleAsync("event-sourcing", "Event Sourcing", "SKU-ES", "Events.");
    Assert.Equal(2, (await LoadPublishedContentsAsync(published.Id)).Length);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Status == ContentStatus.Published && x.Language?.Id == _english.EntityId);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Status == ContentStatus.Published && x.Language?.Id == _english.EntityId);

    ContentDto content = await _contentService.UnpublishAsync(published.Id, _english.EntityId.ToString());

    AssertPublished(content.Invariant);
    AssertUnpublished(Assert.Single(content.Locales));

    PublishedContentEntity remaining = Assert.Single(await LoadPublishedContentsAsync(content.Id));
    Assert.Null(remaining.LanguageId);

    ContentLocaleEntity[] locales = await LoadLocalesAsync(content.Id);
    ContentLocaleEntity invariant = Assert.Single(locales, x => x.LanguageId is null);
    Assert.True(invariant.IsPublished);
    ContentLocaleEntity locale = Assert.Single(locales, x => x.Language?.Id == _english.EntityId);
    Assert.False(locale.IsPublished);
    Assert.Null(locale.PublishedVersion);

    Assert.Contains(await LoadFieldIndexesAsync(content.Id), x => x.Status == ContentStatus.Published && x.LanguageId is null);
    Assert.DoesNotContain(await LoadFieldIndexesAsync(content.Id), x => x.Status == ContentStatus.Published && x.LanguageId is not null);
    Assert.Contains(await LoadFieldIndexesAsync(content.Id), x => x.Status == ContentStatus.Latest && x.Language?.Id == _english.EntityId);
    Assert.Contains(await LoadUniqueIndexesAsync(content.Id), x => x.Status == ContentStatus.Latest && x.Language?.Id == _english.EntityId);
    Assert.DoesNotContain(await LoadUniqueIndexesAsync(content.Id), x => x.Status == ContentStatus.Published && x.LanguageId is not null);
  }

  [Fact(DisplayName = "It should cascade-delete PublishedContent and indexes when a published locale is removed.")]
  public async Task Given_PublishedLocale_When_DeleteLocale_Then_PublishedContentCascaded()
  {
    ContentDto published = await PublishArticleAsync("sagas", "Sagas", "SKU-SAGA-EN", "English saga.");
    await _contentService.SaveLocaleAsync(published.Id, _french.Locale.Code, new SaveContentLocalePayload("sagas-fr")
    {
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-SAGA-FR",
        [_articleBody.UniqueName.Value] = "Saga française."
      }
    });
    await _contentService.PublishAsync(published.Id, _french.Locale.Code);

    Assert.Equal(3, (await LoadPublishedContentsAsync(published.Id)).Length);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Latest);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Published);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Latest);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Published);

    await _contentService.DeleteAsync(published.Id, _french.Locale.Code);

    PublishedContentEntity[] publishedRows = await LoadPublishedContentsAsync(published.Id);
    Assert.Equal(2, publishedRows.Length);
    Assert.DoesNotContain(publishedRows, x => x.Language?.Id == _french.EntityId);
    Assert.Contains(publishedRows, x => x.LanguageId is null);
    Assert.Contains(publishedRows, x => x.Language?.Id == _english.EntityId);

    FieldIndexEntity[] fieldIndices = await LoadFieldIndexesAsync(published.Id);
    Assert.DoesNotContain(fieldIndices, x => x.Language?.Id == _french.EntityId);
    Assert.Contains(fieldIndices, x => x.LanguageId is null && x.Status == ContentStatus.Latest);
    Assert.Contains(fieldIndices, x => x.LanguageId is null && x.Status == ContentStatus.Published);
    Assert.Contains(fieldIndices, x => x.Language?.Id == _english.EntityId && x.Status == ContentStatus.Latest);
    Assert.Contains(fieldIndices, x => x.Language?.Id == _english.EntityId && x.Status == ContentStatus.Published);

    UniqueIndexEntity[] uniqueIndices = await LoadUniqueIndexesAsync(published.Id);
    Assert.DoesNotContain(uniqueIndices, x => x.Language?.Id == _french.EntityId);
    Assert.Contains(uniqueIndices, x => x.LanguageId is null && x.Status == ContentStatus.Latest);
    Assert.Contains(uniqueIndices, x => x.LanguageId is null && x.Status == ContentStatus.Published);
    Assert.Contains(uniqueIndices, x => x.Language?.Id == _english.EntityId && x.Status == ContentStatus.Latest);
    Assert.Contains(uniqueIndices, x => x.Language?.Id == _english.EntityId && x.Status == ContentStatus.Published);
  }

  [Fact(DisplayName = "It should cascade-delete latest indexes when an unpublished locale is removed from published content.")]
  public async Task Given_UnpublishedLocaleOnPublishedContent_When_DeleteLocale_Then_LatestIndexesCascaded()
  {
    ContentDto published = await PublishArticleAsync("mixed-locale", "Mixed Locale", "SKU-MIX-EN", "English mixed.");
    await _contentService.SaveLocaleAsync(published.Id, _french.Locale.Code, new SaveContentLocalePayload("locale-mixte")
    {
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-MIX-FR",
        [_articleBody.UniqueName.Value] = "Corps mixte."
      }
    });

    Assert.Equal(2, (await LoadPublishedContentsAsync(published.Id)).Length);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Latest);
    Assert.DoesNotContain(await LoadFieldIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Published);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Latest);

    await _contentService.DeleteAsync(published.Id, _french.Locale.Code);

    Assert.Equal(2, (await LoadPublishedContentsAsync(published.Id)).Length);
    Assert.DoesNotContain(await LoadFieldIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId);
    Assert.DoesNotContain(await LoadUniqueIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Language?.Id == _english.EntityId && x.Status == ContentStatus.Published);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.LanguageId is null && x.Status == ContentStatus.Published);
  }

  [Fact(DisplayName = "It should cascade-delete all PublishedContent rows and indexes when a published content is deleted.")]
  public async Task Given_PublishedContent_When_DeleteContent_Then_PublishedContentCascaded()
  {
    ContentDto published = await PublishArticleAsync("outbox", "Outbox", "SKU-OUTBOX", "Outbox body.");
    await _contentService.SaveLocaleAsync(published.Id, _french.Locale.Code, new SaveContentLocalePayload("outbox-fr")
    {
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-OUTBOX-FR",
        [_articleBody.UniqueName.Value] = "Corps outbox."
      }
    });

    Assert.Equal(2, (await LoadPublishedContentsAsync(published.Id)).Length);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Status == ContentStatus.Latest);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Status == ContentStatus.Published);
    Assert.Contains(await LoadFieldIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Latest);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Status == ContentStatus.Latest);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Status == ContentStatus.Published);
    Assert.Contains(await LoadUniqueIndexesAsync(published.Id), x => x.Language?.Id == _french.EntityId && x.Status == ContentStatus.Latest);

    await _contentService.DeleteAsync(published.Id);

    Assert.Empty(await LoadPublishedContentsAsync(published.Id));
    Assert.Empty(await LoadFieldIndexesAsync(published.Id));
    Assert.Empty(await LoadUniqueIndexesAsync(published.Id));
    Assert.Empty(await LoadLocalesAsync(published.Id));
    Assert.Empty(await _database.PublishedContents.AsNoTracking().Where(x => x.Content!.Id == published.Id).ToArrayAsync());
    Assert.Empty(await _database.FieldIndex.AsNoTracking().Where(x => x.Content!.Id == published.Id).ToArrayAsync());
    Assert.Empty(await _database.UniqueIndex.AsNoTracking().Where(x => x.Content!.Id == published.Id).ToArrayAsync());
  }

  [Fact(DisplayName = "It should throw FieldValueConflictException when publishing a unique value still used by another published content.")]
  public async Task Given_PublishedUniqueValueFreedOnDraft_When_OtherContentPublishesSameValue_Then_FieldValueConflictException()
  {
    ContentDto first = await PublishPageAsync("first-page", "First", "shared-slug");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "first-page")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "First",
        [_pageSlug.UniqueName.Value] = "first-slug"
      }
    }, first.Id);

    ContentDto second = await CreatePageAsync("second-page", "Second", "shared-slug");

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _contentService.PublishAsync(second.Id));

    Assert.Equal(second.Id, exception.Data["ContentId"]);
    IEnumerable<FieldConflictFailure> errors = Assert.IsAssignableFrom<IEnumerable<FieldConflictFailure>>(exception.Data["Errors"]);
    Assert.Contains(errors, error => error.ErrorCode == "UniqueFieldValidator");

    Assert.Empty(await LoadPublishedContentsAsync(second.Id));
    Assert.DoesNotContain(await LoadUniqueIndexesAsync(second.Id), x => x.Status == ContentStatus.Published);
    Assert.Contains(await LoadUniqueIndexesAsync(first.Id), x => x.Status == ContentStatus.Published && x.Value == "shared-slug");
  }

  [Fact(DisplayName = "It should allow publishing a unique value after the conflicting published content is unpublished.")]
  public async Task Given_UnpublishedUniqueContent_When_Publish_Then_UniqueValueReused()
  {
    ContentDto first = await PublishPageAsync("first-reuse", "First", "reusable");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "first-reuse")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "First",
        [_pageSlug.UniqueName.Value] = "first-reuse"
      }
    }, first.Id);
    ContentDto second = await CreatePageAsync("second-reuse", "Second", "reusable");
    await _contentService.UnpublishAsync(first.Id);

    ContentDto published = await _contentService.PublishAsync(second.Id);

    AssertPublished(published.Invariant, published.Version);
    UniqueIndexEntity[] uniqueIndices = await LoadUniqueIndexesAsync(published.Id);
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.Value == "reusable");
    Assert.DoesNotContain(await LoadUniqueIndexesAsync(first.Id), x => x.Status == ContentStatus.Published);
  }

  [Fact(DisplayName = "It should allow the same published unique locale value in a different language.")]
  public async Task Given_PublishedUniqueLocaleValue_When_PublishInOtherLanguage_Then_Allowed()
  {
    await PublishArticleAsync("english-article", "English Article", "SKU-LANG", "English body.");

    ContentDto french = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, "article-francais")
    {
      FieldValues = { [_articleTitle.UniqueName.Value] = "Article français" }
    })).Content;
    await _contentService.SaveLocaleAsync(french.Id, _french.Locale.Code, new SaveContentLocalePayload("article-francais")
    {
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-LANG",
        [_articleBody.UniqueName.Value] = "Corps français."
      }
    });

    ContentDto published = await _contentService.PublishAsync(french.Id, _french.Locale.Code);

    AssertPublished(Assert.Single(published.Locales), published.Version);
    UniqueIndexEntity[] localeIndices = await _database.UniqueIndex.AsNoTracking()
      .Include(x => x.Language)
      .Include(x => x.FieldDefinition)
      .Where(x => x.FieldDefinition!.Id == _articleSku.Id && x.Status == ContentStatus.Published)
      .ToArrayAsync();
    Assert.Equal(2, localeIndices.Length);
    Assert.Contains(localeIndices, x => x.Language!.Id == _english.EntityId && x.Value == "SKU-LANG");
    Assert.Contains(localeIndices, x => x.Language!.Id == _french.EntityId && x.Value == "SKU-LANG");
  }

  [Fact(DisplayName = "It should throw ContentUniqueNameAlreadyUsedException when publishing a unique name still used by another published content.")]
  public async Task Given_PublishedUniqueNameFreedOnDraft_When_OtherContentPublishesSameName_Then_ContentUniqueNameAlreadyUsedException()
  {
    ContentDto first = await PublishPageAsync("shared-name", "First", "first-slug");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "renamed-first")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "First",
        [_pageSlug.UniqueName.Value] = "first-slug"
      }
    }, first.Id);

    ContentDto second = await CreatePageAsync("shared-name", "Second", "second-slug");

    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _contentService.PublishAsync(second.Id));
    Assert.Equal(second.Id, exception.Data["ContentId"]);
    Assert.Equal(ContentStatus.Published, exception.Data["ContentStatus"]);
    Assert.Equal(first.Id, exception.Data["ConflictId"]);
    Assert.Equal("shared-name", exception.Data["AttemptedValue"]);
    Assert.Null(exception.Data["LanguageId"]);

    PublishedContentEntity remaining = Assert.Single(await LoadPublishedContentsAsync(first.Id));
    Assert.Equal("shared-name", remaining.UniqueName);
    Assert.Empty(await LoadPublishedContentsAsync(second.Id));
  }

  [Fact(DisplayName = "It should throw ContentUniqueNameAlreadyUsedException when publishing a locale unique name still used by another published locale.")]
  public async Task Given_PublishedLocaleUniqueNameFreedOnDraft_When_OtherContentPublishesSameName_Then_ContentUniqueNameAlreadyUsedException()
  {
    ContentDto first = await PublishArticleAsync("first-article", "First Article", "SKU-FIRST", "First body.");
    await _contentService.SaveLocaleAsync(first.Id, _english.Locale.Code, new SaveContentLocalePayload("renamed-first")
    {
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-FIRST",
        [_articleBody.UniqueName.Value] = "First body."
      }
    });

    ContentDto second = await CreateArticleAsync("second-article", "Second Article", "SKU-SECOND", "Second body.");
    await _contentService.SaveLocaleAsync(second.Id, _english.Locale.Code, new SaveContentLocalePayload("first-article")
    {
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = "SKU-SECOND",
        [_articleBody.UniqueName.Value] = "Second body."
      }
    });

    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _contentService.PublishAsync(second.Id, _english.Locale.Code));
    Assert.Equal(second.Id, exception.Data["ContentId"]);
    Assert.Equal(ContentStatus.Published, exception.Data["ContentStatus"]);
    Assert.Equal(first.Id, exception.Data["ConflictId"]);
    Assert.Equal("first-article", exception.Data["AttemptedValue"]);
    Assert.Equal(_english.EntityId, exception.Data["LanguageId"]);

    PublishedContentEntity remaining = Assert.Single(await LoadPublishedContentsAsync(first.Id), x => x.Language?.Id == _english.EntityId);
    Assert.Equal("first-article", remaining.UniqueName);
    Assert.DoesNotContain(await LoadPublishedContentsAsync(second.Id), x => x.Language?.Id == _english.EntityId);
  }

  [Fact(DisplayName = "It should allow publishing a unique name after the conflicting published content is unpublished.")]
  public async Task Given_UnpublishedUniqueName_When_Publish_Then_UniqueNameReused()
  {
    ContentDto first = await PublishPageAsync("shared-reuse", "First", "first-reuse-slug");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "renamed-reuse")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "First",
        [_pageSlug.UniqueName.Value] = "first-reuse-slug"
      }
    }, first.Id);
    ContentDto second = await CreatePageAsync("shared-reuse", "Second", "second-reuse-slug");
    await _contentService.UnpublishAsync(first.Id);

    ContentDto published = await _contentService.PublishAsync(second.Id);

    AssertPublished(published.Invariant, published.Version);
    PublishedContentEntity snapshot = Assert.Single(await LoadPublishedContentsAsync(published.Id));
    Assert.Equal("shared-reuse", snapshot.UniqueName);
    Assert.Empty(await LoadPublishedContentsAsync(first.Id));
  }

  [Fact(DisplayName = "It should allow publishing a unique name after the conflicting content republishes under a new name.")]
  public async Task Given_RepublishedUnderNewName_When_OtherContentPublishesOldName_Then_Published()
  {
    ContentDto first = await PublishPageAsync("old-name", "First", "first-old-slug");
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "new-name")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "First",
        [_pageSlug.UniqueName.Value] = "first-old-slug"
      }
    }, first.Id);
    await _contentService.PublishAsync(first.Id);

    ContentDto second = await CreatePageAsync("old-name", "Second", "second-old-slug");
    ContentDto published = await _contentService.PublishAsync(second.Id);

    AssertPublished(published.Invariant, published.Version);
    Assert.Equal("new-name", Assert.Single(await LoadPublishedContentsAsync(first.Id)).UniqueName);
    Assert.Equal("old-name", Assert.Single(await LoadPublishedContentsAsync(published.Id)).UniqueName);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when publishing missing content.")]
  public async Task Given_NotExist_When_Publish_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(() => _contentService.PublishAsync(Guid.NewGuid()));
    await Assert.ThrowsAsync<EntityNotFoundException>(() => _contentService.UnpublishAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the language was not found.")]
  public async Task Given_MissingLanguage_When_Publish_Then_EntityNotFoundException()
  {
    ContentDto content = await CreateArticleAsync("missing-language", "Title", "SKU-MISS", "Body.");

    await Assert.ThrowsAsync<EntityNotFoundException>(() => _contentService.PublishAsync(content.Id, "de"));
    await Assert.ThrowsAsync<EntityNotFoundException>(() => _contentService.UnpublishAsync(content.Id, "de"));
    Assert.Empty(await LoadPublishedContentsAsync(content.Id));
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when publishing content from another realm.")]
  public async Task Given_OtherRealmContent_When_Publish_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    ContentDto foreign = await SavePageInRealmAsync(otherRealm, "foreign");

    await Assert.ThrowsAsync<EntityNotFoundException>(() => _contentService.PublishAsync(foreign.Id));

    await UseRealmAsync(otherRealm);
    Assert.Empty(await LoadPublishedContentsAsync(foreign.Id));
  }

  private async Task<ContentDto> CreatePageAsync(string uniqueName, string title, string slug)
  {
    return (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, uniqueName)
    {
      DisplayName = title,
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = title,
        [_pageSlug.UniqueName.Value] = slug
      }
    })).Content;
  }

  private async Task<ContentDto> PublishPageAsync(string uniqueName, string title, string slug)
  {
    ContentDto content = await CreatePageAsync(uniqueName, title, slug);
    return await _contentService.PublishAsync(content.Id);
  }

  private async Task<ContentDto> CreateArticleAsync(string uniqueName, string title, string sku, string body)
  {
    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, uniqueName)
    {
      DisplayName = title,
      FieldValues = { [_articleTitle.UniqueName.Value] = title }
    })).Content;

    return await _contentService.SaveLocaleAsync(content.Id, _english.Locale.Code, new SaveContentLocalePayload(uniqueName)
    {
      DisplayName = title,
      FieldValues =
      {
        [_articleSku.UniqueName.Value] = sku,
        [_articleBody.UniqueName.Value] = body
      }
    });
  }

  private async Task<ContentDto> PublishArticleAsync(string uniqueName, string title, string sku, string body)
  {
    ContentDto content = await CreateArticleAsync(uniqueName, title, sku, body);
    return await _contentService.PublishAsync(content.Id);
  }

  private async Task<PublishedContentEntity[]> LoadPublishedContentsAsync(Guid contentId)
  {
    return await _database.PublishedContents.AsNoTracking()
      .Include(x => x.Content)
      .Include(x => x.Language)
      .Where(x => x.Content!.Id == contentId)
      .ToArrayAsync();
  }

  private async Task<ContentLocaleEntity[]> LoadLocalesAsync(Guid contentId)
  {
    return await _database.ContentLocales.AsNoTracking()
      .Include(x => x.Content)
      .Include(x => x.Language)
      .Where(x => x.Content!.Id == contentId)
      .ToArrayAsync();
  }

  private async Task<FieldIndexEntity[]> LoadFieldIndexesAsync(Guid contentId)
  {
    return await _database.FieldIndex.AsNoTracking()
      .Include(x => x.Content)
      .Include(x => x.Language)
      .Include(x => x.FieldDefinition)
      .Where(x => x.Content!.Id == contentId)
      .ToArrayAsync();
  }

  private async Task<UniqueIndexEntity[]> LoadUniqueIndexesAsync(Guid contentId)
  {
    return await _database.UniqueIndex.AsNoTracking()
      .Include(x => x.Content)
      .Include(x => x.Language)
      .Include(x => x.FieldDefinition)
      .Where(x => x.Content!.Id == contentId)
      .ToArrayAsync();
  }

  private static void AssertPublished(ContentLocaleDto locale, long? expectedVersion = null)
  {
    Assert.True(locale.IsPublished);
    Assert.NotNull(locale.PublishedVersion);
    if (expectedVersion.HasValue)
    {
      Assert.Equal(expectedVersion.Value, locale.PublishedVersion);
    }
    Assert.NotNull(locale.PublishedBy);
    Assert.Equal(ActorType.User, locale.PublishedBy.Type);
    Assert.Equal("admin", locale.PublishedBy.DisplayName);
    Assert.NotNull(locale.PublishedOn);
    Assert.Equal(DateTime.UtcNow, locale.PublishedOn.Value, TimeSpan.FromSeconds(10));
  }

  private static void AssertUnpublished(ContentLocaleDto locale)
  {
    Assert.False(locale.IsPublished);
    Assert.Null(locale.PublishedVersion);
    Assert.Null(locale.PublishedBy);
    Assert.Null(locale.PublishedOn);
  }

  private static void AssertPublishedContent(PublishedContentEntity published, ContentLocaleDto locale, Guid? languageId)
  {
    Assert.Equal(locale.UniqueName, published.UniqueName);
    Assert.Equal(locale.DisplayName, published.DisplayName);
    Assert.Equal(locale.Description, published.Description);
    Assert.Equal(locale.PublishedVersion, published.Version);
    Assert.Equal(languageId, published.Language?.Id);
    Assert.Equal(DateTime.UtcNow, published.PublishedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertIndexPair(FieldIndexEntity[] indices, Guid fieldId, Guid? languageId, string value)
  {
    FieldIndexEntity[] matches = indices.Where(x => x.FieldDefinition!.Id == fieldId && x.Language?.Id == languageId).ToArray();
    Assert.Equal(2, matches.Length);
    Assert.Contains(matches, x => x.Status == ContentStatus.Latest && x.String == value);
    Assert.Contains(matches, x => x.Status == ContentStatus.Published && x.String == value);
  }

  private ContentType CreateContentType(string uniqueName, bool isInvariant)
  {
    return new ContentTypeBuilder()
      .WithRealm(Context.Realm!)
      .WithUniqueName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithDisplayName(uniqueName)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private static FieldDefinition CreateField(
    FieldTypeId fieldTypeId,
    string uniqueName,
    bool isInvariant,
    bool isRequired = false,
    bool isIndexed = false,
    bool isUnique = false)
  {
    return new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldTypeId)
      .WithUniqueName(uniqueName)
      .WithDisplayName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithIsRequired(isRequired)
      .WithIsIndexed(isIndexed)
      .WithIsUnique(isUnique)
      .Build();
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

  private async Task<ContentDto> SavePageInRealmAsync(Realm realm, string uniqueName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    ContentType contentType = CreateContentType("foreign-page", isInvariant: true);
    await _contentTypeRepository.SaveAsync(contentType);
    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(contentType.UniqueName.Value, uniqueName)
    {
      DisplayName = "Foreign"
    })).Content;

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
