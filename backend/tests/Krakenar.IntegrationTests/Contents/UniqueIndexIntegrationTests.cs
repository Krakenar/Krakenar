using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class UniqueIndexIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IFieldDefinitionService _fieldDefinitionService;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly ILanguageRepository _languageRepository;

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

  public UniqueIndexIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _fieldDefinitionService = ServiceProvider.GetRequiredService<IFieldDefinitionService>();
    _fieldTypeRepository = ServiceProvider.GetRequiredService<IFieldTypeRepository>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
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
    _pageTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true);
    _pageSlug = CreateField(_stringFieldType.Id, "Slug", isInvariant: true, isUnique: true);
    _pageType.SetField(_pageTitle, Context.Timestamp, Context.Party);
    _pageType.SetField(_pageSlug, Context.Timestamp, Context.Party);

    _articleType = CreateContentType("article", isInvariant: false);
    _articleTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true, isUnique: true);
    _articleSku = CreateField(_stringFieldType.Id, "Sku", isInvariant: false, isUnique: true);
    _articleBody = CreateField(_stringFieldType.Id, "Body", isInvariant: false);
    _articleType.SetField(_articleTitle, Context.Timestamp, Context.Party);
    _articleType.SetField(_articleSku, Context.Timestamp, Context.Party);
    _articleType.SetField(_articleBody, Context.Timestamp, Context.Party);

    await _contentTypeRepository.SaveAsync([_pageType, _articleType]);
  }

  [Fact(DisplayName = "It should create UniqueIndex rows when an invariant content is created.")]
  public async Task Given_UniqueInvariantFieldValues_When_Create_Then_UniqueIndexCreated()
  {
    ContentDto content = await CreatePageAsync("home", " Home ", " home ");

    UniqueIndexEntity[] indices = await LoadUniqueIndexesAsync(content.Id);
    UniqueIndexEntity index = Assert.Single(indices);
    Assert.Equal(ContentStatus.Latest, index.Status);
    Assert.Null(index.LanguageId);
    Assert.Equal("home", index.Value);
    Assert.Equal("HOME", index.ValueNormalized);
    Assert.Equal(UniqueIndexEntity.CreateKey(_pageSlug.Id, "home"), index.Key);
    Assert.Equal(_pageSlug.Id, index.FieldDefinition!.Id);
    Assert.Equal(content.Id, index.Content!.Id);
    Assert.NotNull(index.RealmId);
    Assert.DoesNotContain(indices, x => x.FieldDefinition!.Id == _pageTitle.Id);
  }

  [Fact(DisplayName = "It should create UniqueIndex rows when a content locale is created.")]
  public async Task Given_UniqueLocaleFieldValues_When_Create_Then_UniqueIndexCreated()
  {
    ContentDto content = await CreateArticleAsync("clean-architecture", "Clean Architecture", "SKU-001", _english.Locale.Code, "Not unique.");

    UniqueIndexEntity[] indices = await LoadUniqueIndexesAsync(content.Id);
    Assert.Equal(2, indices.Length);

    UniqueIndexEntity invariant = Assert.Single(indices, x => x.LanguageId is null);
    Assert.Equal("Clean Architecture", invariant.Value);
    Assert.Equal(_articleTitle.Id, invariant.FieldDefinition!.Id);

    UniqueIndexEntity locale = Assert.Single(indices, x => x.LanguageId is not null);
    Assert.Equal(_english.EntityId, locale.Language!.Id);
    Assert.Equal("SKU-001", locale.Value);
    Assert.Equal("SKU-001", locale.ValueNormalized);
    Assert.Equal(_articleSku.Id, locale.FieldDefinition!.Id);

    Assert.DoesNotContain(indices, x => x.FieldDefinition!.Id == _articleBody.Id);
  }

  [Fact(DisplayName = "It should create UniqueIndex rows when a new locale is added to existing content.")]
  public async Task Given_ExistingContent_When_SaveNewLocale_Then_UniqueIndexCreated()
  {
    ContentDto content = await CreateArticleAsync("hexagonal", "Hexagonal", "SKU-EN", _english.Locale.Code);

    await _contentService.SaveLocaleAsync(content.Id, _french.Locale.Code, new SaveContentLocalePayload("architecture-hexagonale")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-FR" }
    });

    UniqueIndexEntity[] indices = await LoadUniqueIndexesAsync(content.Id);
    Assert.Equal(3, indices.Length);
    Assert.Contains(indices, x => x.LanguageId is null && x.Value == "Hexagonal");
    Assert.Contains(indices, x => x.LanguageId is not null && x.Language!.Id == _english.EntityId && x.Value == "SKU-EN");
    Assert.Contains(indices, x => x.LanguageId is not null && x.Language!.Id == _french.EntityId && x.Value == "SKU-FR");
  }

  [Fact(DisplayName = "It should update UniqueIndex rows when an invariant is modified.")]
  public async Task Given_UniqueInvariant_When_Replace_Then_UniqueIndexUpdated()
  {
    ContentDto content = await CreatePageAsync("about", slug: "about");

    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "about-us" }
    }, content.Id);

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(content.Id));
    Assert.Equal("about-us", index.Value);
    Assert.Equal("ABOUT-US", index.ValueNormalized);
    Assert.Equal(UniqueIndexEntity.CreateKey(_pageSlug.Id, "about-us"), index.Key);
    Assert.Equal(ContentStatus.Latest, index.Status);
  }

  [Fact(DisplayName = "It should update UniqueIndex rows when a locale is modified.")]
  public async Task Given_UniqueLocale_When_SaveLocale_Then_UniqueIndexUpdated()
  {
    ContentDto content = await CreateArticleAsync("onion", "Onion", "SKU-OLD", _english.Locale.Code);

    await _contentService.SaveLocaleAsync(content.Id, _english.Locale.Code, new SaveContentLocalePayload("onion")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-NEW" }
    });

    UniqueIndexEntity locale = Assert.Single(
      await LoadUniqueIndexesAsync(content.Id),
      x => x.LanguageId is not null);
    Assert.Equal("SKU-NEW", locale.Value);
    Assert.Equal(UniqueIndexEntity.CreateKey(_articleSku.Id, "SKU-NEW"), locale.Key);
  }

  [Fact(DisplayName = "It should keep the UniqueIndex row when a content saves its own unique value.")]
  public async Task Given_OwnUniqueValue_When_Replace_Then_UniqueIndexKept()
  {
    ContentDto content = await CreatePageAsync("contact", slug: "contact");

    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "contact")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "contact" }
    }, content.Id);

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(content.Id));
    Assert.Equal("contact", index.Value);
  }

  [Fact(DisplayName = "It should remove UniqueIndex rows when a unique field value is cleared on replace.")]
  public async Task Given_UniqueFieldValue_When_ClearedOnReplace_Then_UniqueIndexRemoved()
  {
    ContentDto content = await CreatePageAsync("careers", slug: "careers");
    Assert.Single(await LoadUniqueIndexesAsync(content.Id));

    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "careers"), content.Id);

    Assert.Empty(await LoadUniqueIndexesAsync(content.Id));
  }

  [Fact(DisplayName = "It should cascade-delete UniqueIndex rows when a content locale is removed.")]
  public async Task Given_UniqueLocale_When_DeleteLocale_Then_UniqueIndexCascaded()
  {
    ContentDto content = await CreateArticleAsync("ddd", "DDD", "SKU-DDD-EN", _english.Locale.Code);
    await _contentService.SaveLocaleAsync(content.Id, _french.Locale.Code, new SaveContentLocalePayload("conception-domaine")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-DDD-FR" }
    });

    Assert.Equal(3, (await LoadUniqueIndexesAsync(content.Id)).Length);

    await _contentService.DeleteAsync(content.Id, _french.Locale.Code);

    UniqueIndexEntity[] indices = await LoadUniqueIndexesAsync(content.Id);
    Assert.Equal(2, indices.Length);
    Assert.DoesNotContain(indices, x => x.Language?.Id == _french.EntityId);
    Assert.Contains(indices, x => x.LanguageId is null);
    Assert.Contains(indices, x => x.Language?.Id == _english.EntityId);
  }

  [Fact(DisplayName = "It should cascade-delete all UniqueIndex rows when a content is deleted.")]
  public async Task Given_UniqueContent_When_DeleteContent_Then_UniqueIndexCascaded()
  {
    ContentDto content = await CreateArticleAsync("cqrs", "CQRS", "SKU-CQRS", _english.Locale.Code);
    await _contentService.SaveLocaleAsync(content.Id, _french.Locale.Code, new SaveContentLocalePayload("cqrs-fr")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-CQRS-FR" }
    });

    Assert.Equal(3, (await LoadUniqueIndexesAsync(content.Id)).Length);

    await _contentService.DeleteAsync(content.Id);

    Assert.Empty(await LoadUniqueIndexesAsync(content.Id));
    Assert.Empty(await _database.UniqueIndex.AsNoTracking().Where(x => x.Content!.Id == content.Id).ToArrayAsync());
  }

  [Fact(DisplayName = "It should cascade-delete UniqueIndex rows when a unique field definition is deleted.")]
  public async Task Given_UniqueField_When_DeleteFieldDefinition_Then_UniqueIndexCascaded()
  {
    ContentDto content = await CreateArticleAsync("field-delete", "Field Delete", "SKU-DELETE", _english.Locale.Code);
    Assert.Equal(2, (await LoadUniqueIndexesAsync(content.Id)).Length);

    await _fieldDefinitionService.DeleteAsync(_articleType.EntityId, _articleSku.Id);

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(content.Id));
    Assert.Equal(_articleTitle.Id, index.FieldDefinition!.Id);
    Assert.Equal("Field Delete", index.Value);
  }

  [Fact(DisplayName = "It should throw FieldValueConflictException when a unique locale value conflicts in the same language.")]
  public async Task Given_UniqueLocaleConflict_When_Create_Then_FieldValueConflictException()
  {
    await CreateArticleAsync("first-article", "First Article", "SKU-SHARED", _english.Locale.Code);

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => CreateArticleAsync("second-article", "Second Article", "SKU-SHARED", _english.Locale.Code));

    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    IEnumerable<FieldConflictFailure> errors = Assert.IsAssignableFrom<IEnumerable<FieldConflictFailure>>(exception.Data["Errors"]);
    Assert.Contains(errors, error => error.ErrorCode == "UniqueFieldValidator");
  }

  [Fact(DisplayName = "It should allow the same unique locale value in a different language.")]
  public async Task Given_UniqueLocaleValue_When_CreateInOtherLanguage_Then_Allowed()
  {
    await CreateArticleAsync("english-article", "English Article", "SKU-LANG", _english.Locale.Code);

    ContentDto french = await CreateArticleAsync("article-francais", "Article français", "SKU-LANG", _french.Locale.Code);

    UniqueIndexEntity[] localeIndices = await _database.UniqueIndex.AsNoTracking()
      .Include(x => x.Language)
      .Include(x => x.FieldDefinition)
      .Where(x => x.FieldDefinition!.Id == _articleSku.Id)
      .ToArrayAsync();
    Assert.Equal(2, localeIndices.Length);
    Assert.Contains(localeIndices, x => x.Language!.Id == _english.EntityId && x.Value == "SKU-LANG");
    Assert.Contains(localeIndices, x => x.Language!.Id == _french.EntityId && x.Value == "SKU-LANG");
    Assert.Equal("SKU-LANG", Assert.Single(await LoadUniqueIndexesAsync(french.Id), x => x.LanguageId is not null).Value);
  }

  [Fact(DisplayName = "It should throw FieldValueConflictException when a unique field value conflicts ignoring case.")]
  public async Task Given_UniqueValueDifferentCase_When_Create_Then_FieldValueConflictException()
  {
    await CreatePageAsync("first-page", slug: "Shared-Slug");

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => CreatePageAsync("second-page", slug: "shared-slug"));

    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    IEnumerable<FieldConflictFailure> errors = Assert.IsAssignableFrom<IEnumerable<FieldConflictFailure>>(exception.Data["Errors"]);
    Assert.Contains(errors, error => error.ErrorCode == "UniqueFieldValidator");
  }

  [Fact(DisplayName = "It should allow a unique field value after the conflicting content is deleted.")]
  public async Task Given_DeletedUniqueContent_When_Create_Then_UniqueValueReused()
  {
    ContentDto first = await CreatePageAsync("first-reuse", slug: "reusable");
    await _contentService.DeleteAsync(first.Id);

    ContentDto second = await CreatePageAsync("second-reuse", slug: "reusable");

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(second.Id));
    Assert.Equal("reusable", index.Value);
    Assert.Empty(await LoadUniqueIndexesAsync(first.Id));
  }

  [Fact(DisplayName = "It should throw FieldValueConflictException when updating to a unique value already used by another content.")]
  public async Task Given_UniqueValueUsedByOtherContent_When_Replace_Then_FieldValueConflictException()
  {
    await CreatePageAsync("taken", slug: "taken-slug");
    ContentDto other = await CreatePageAsync("free", slug: "free-slug");

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "free")
      {
        FieldValues = { [_pageSlug.UniqueName.Value] = "taken-slug" }
      }, other.Id));

    Assert.Equal(other.Id, exception.Data["ContentId"]);
    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(other.Id));
    Assert.Equal("free-slug", index.Value);
  }

  private async Task<ContentDto> CreatePageAsync(string uniqueName, string? title = null, string? slug = null)
  {
    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, uniqueName);
    if (title is not null)
    {
      payload.FieldValues[_pageTitle.UniqueName.Value] = title;
    }
    if (slug is not null)
    {
      payload.FieldValues[_pageSlug.UniqueName.Value] = slug;
    }

    return (await _contentService.CreateOrReplaceAsync(payload)).Content;
  }

  private async Task<ContentDto> CreateArticleAsync(string uniqueName, string title, string sku, string language, string? body = null)
  {
    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, uniqueName)
    {
      FieldValues = { [_articleTitle.UniqueName.Value] = title }
    })).Content;

    SaveContentLocalePayload locale = new(uniqueName)
    {
      FieldValues = { [_articleSku.UniqueName.Value] = sku }
    };
    if (body is not null)
    {
      locale.FieldValues[_articleBody.UniqueName.Value] = body;
    }

    return await _contentService.SaveLocaleAsync(content.Id, language, locale);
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

  private static FieldDefinition CreateField(FieldTypeId fieldTypeId, string uniqueName, bool isInvariant, bool isUnique = false)
  {
    return new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldTypeId)
      .WithUniqueName(uniqueName)
      .WithDisplayName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithIsUnique(isUnique)
      .Build();
  }
}
