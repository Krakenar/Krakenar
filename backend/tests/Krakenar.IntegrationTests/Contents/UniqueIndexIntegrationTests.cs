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
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "home")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = " Home ",
        [_pageSlug.UniqueName.Value] = " home "
      }
    });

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
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "clean-architecture")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Clean Architecture",
        [_articleSku.UniqueName.Value] = "SKU-001",
        [_articleBody.UniqueName.Value] = "Not unique."
      }
    });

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
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "hexagonal")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Hexagonal",
        [_articleSku.UniqueName.Value] = "SKU-EN"
      }
    });

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("architecture-hexagonale")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-FR" }
    }, _french.Locale.Code);

    UniqueIndexEntity[] indices = await LoadUniqueIndexesAsync(content.Id);
    Assert.Equal(3, indices.Length);
    Assert.Contains(indices, x => x.LanguageId is null && x.Value == "Hexagonal");
    Assert.Contains(indices, x => x.LanguageId is not null && x.Language!.Id == _english.EntityId && x.Value == "SKU-EN");
    Assert.Contains(indices, x => x.LanguageId is not null && x.Language!.Id == _french.EntityId && x.Value == "SKU-FR");
  }

  [Fact(DisplayName = "It should update UniqueIndex rows when an invariant is modified.")]
  public async Task Given_UniqueInvariant_When_SaveLocale_Then_UniqueIndexUpdated()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "about")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "about" }
    });

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("about")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "about-us" }
    });

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(content.Id));
    Assert.Equal("about-us", index.Value);
    Assert.Equal("ABOUT-US", index.ValueNormalized);
    Assert.Equal(UniqueIndexEntity.CreateKey(_pageSlug.Id, "about-us"), index.Key);
    Assert.Equal(ContentStatus.Latest, index.Status);
  }

  [Fact(DisplayName = "It should update UniqueIndex rows when a locale is modified.")]
  public async Task Given_UniqueLocale_When_SaveLocale_Then_UniqueIndexUpdated()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "onion")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Onion",
        [_articleSku.UniqueName.Value] = "SKU-OLD"
      }
    });

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("onion")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-NEW" }
    }, _english.Locale.Code);

    UniqueIndexEntity locale = Assert.Single(
      await LoadUniqueIndexesAsync(content.Id),
      x => x.LanguageId is not null);
    Assert.Equal("SKU-NEW", locale.Value);
    Assert.Equal(UniqueIndexEntity.CreateKey(_articleSku.Id, "SKU-NEW"), locale.Key);
  }

  [Fact(DisplayName = "It should keep the UniqueIndex row when a content saves its own unique value.")]
  public async Task Given_OwnUniqueValue_When_SaveLocale_Then_UniqueIndexKept()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "contact")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "contact" }
    });

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("contact")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "contact" }
    });

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(content.Id));
    Assert.Equal("contact", index.Value);
  }

  [Fact(DisplayName = "It should remove UniqueIndex rows when a unique field value is cleared on save.")]
  public async Task Given_UniqueFieldValue_When_ClearedOnSave_Then_UniqueIndexRemoved()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "careers")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "careers" }
    });
    Assert.Single(await LoadUniqueIndexesAsync(content.Id));

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("careers"));

    Assert.Empty(await LoadUniqueIndexesAsync(content.Id));
  }

  [Fact(DisplayName = "It should cascade-delete UniqueIndex rows when a content locale is removed.")]
  public async Task Given_UniqueLocale_When_DeleteLocale_Then_UniqueIndexCascaded()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "ddd")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "DDD",
        [_articleSku.UniqueName.Value] = "SKU-DDD-EN"
      }
    });
    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("conception-domaine")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-DDD-FR" }
    }, _french.Locale.Code);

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
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "cqrs")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "CQRS",
        [_articleSku.UniqueName.Value] = "SKU-CQRS"
      }
    });
    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("cqrs-fr")
    {
      FieldValues = { [_articleSku.UniqueName.Value] = "SKU-CQRS-FR" }
    }, _french.Locale.Code);

    Assert.Equal(3, (await LoadUniqueIndexesAsync(content.Id)).Length);

    await _contentService.DeleteAsync(content.Id);

    Assert.Empty(await LoadUniqueIndexesAsync(content.Id));
    Assert.Empty(await _database.UniqueIndex.AsNoTracking().Where(x => x.Content!.Id == content.Id).ToArrayAsync());
  }

  [Fact(DisplayName = "It should cascade-delete UniqueIndex rows when a unique field definition is deleted.")]
  public async Task Given_UniqueField_When_DeleteFieldDefinition_Then_UniqueIndexCascaded()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "field-delete")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Field Delete",
        [_articleSku.UniqueName.Value] = "SKU-DELETE"
      }
    });
    Assert.Equal(2, (await LoadUniqueIndexesAsync(content.Id)).Length);

    await _fieldDefinitionService.DeleteAsync(_articleType.EntityId, _articleSku.Id);

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(content.Id));
    Assert.Equal(_articleTitle.Id, index.FieldDefinition!.Id);
    Assert.Equal("Field Delete", index.Value);
  }

  [Fact(DisplayName = "It should throw FieldValueConflictException when a unique locale value conflicts in the same language.")]
  public async Task Given_UniqueLocaleConflict_When_Create_Then_FieldValueConflictException()
  {
    await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "first-article")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "First Article",
        [_articleSku.UniqueName.Value] = "SKU-SHARED"
      }
    });

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "second-article")
      {
        Language = _english.Locale.Code,
        FieldValues =
        {
          [_articleTitle.UniqueName.Value] = "Second Article",
          [_articleSku.UniqueName.Value] = "SKU-SHARED"
        }
      }));

    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    IEnumerable<FieldConflictFailure> errors = Assert.IsAssignableFrom<IEnumerable<FieldConflictFailure>>(exception.Data["Errors"]);
    Assert.Contains(errors, error => error.ErrorCode == "UniqueFieldValidator");
  }

  [Fact(DisplayName = "It should allow the same unique locale value in a different language.")]
  public async Task Given_UniqueLocaleValue_When_CreateInOtherLanguage_Then_Allowed()
  {
    await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "english-article")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "English Article",
        [_articleSku.UniqueName.Value] = "SKU-LANG"
      }
    });

    ContentDto french = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "article-francais")
    {
      Language = _french.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Article français",
        [_articleSku.UniqueName.Value] = "SKU-LANG"
      }
    });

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
    await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "first-page")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "Shared-Slug" }
    });

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "second-page")
      {
        FieldValues = { [_pageSlug.UniqueName.Value] = "shared-slug" }
      }));

    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    IEnumerable<FieldConflictFailure> errors = Assert.IsAssignableFrom<IEnumerable<FieldConflictFailure>>(exception.Data["Errors"]);
    Assert.Contains(errors, error => error.ErrorCode == "UniqueFieldValidator");
  }

  [Fact(DisplayName = "It should allow a unique field value after the conflicting content is deleted.")]
  public async Task Given_DeletedUniqueContent_When_Create_Then_UniqueValueReused()
  {
    ContentDto first = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "first-reuse")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "reusable" }
    });
    await _contentService.DeleteAsync(first.Id);

    ContentDto second = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "second-reuse")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "reusable" }
    });

    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(second.Id));
    Assert.Equal("reusable", index.Value);
    Assert.Empty(await LoadUniqueIndexesAsync(first.Id));
  }

  [Fact(DisplayName = "It should throw FieldValueConflictException when updating to a unique value already used by another content.")]
  public async Task Given_UniqueValueUsedByOtherContent_When_SaveLocale_Then_FieldValueConflictException()
  {
    await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "taken")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "taken-slug" }
    });
    ContentDto other = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "free")
    {
      FieldValues = { [_pageSlug.UniqueName.Value] = "free-slug" }
    });

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _contentService.SaveLocaleAsync(other.Id, new SaveContentLocalePayload("free")
      {
        FieldValues = { [_pageSlug.UniqueName.Value] = "taken-slug" }
      }));

    Assert.Equal(other.Id, exception.Data["ContentId"]);
    UniqueIndexEntity index = Assert.Single(await LoadUniqueIndexesAsync(other.Id));
    Assert.Equal("free-slug", index.Value);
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
