using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class FieldIndexIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly ILanguageRepository _languageRepository;

  private FieldType _stringFieldType = null!;
  private ContentType _pageType = null!;
  private ContentType _articleType = null!;
  private Language _english = null!;
  private Language _french = null!;
  private FieldDefinition _pageTitle = null!;
  private FieldDefinition _articleTitle = null!;
  private FieldDefinition _articleBody = null!;
  private FieldDefinition _articleSummary = null!;

  public FieldIndexIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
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
    _pageTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true, isIndexed: true);
    _pageType.SetField(_pageTitle, Context.Timestamp, Context.Party);

    _articleType = CreateContentType("article", isInvariant: false);
    _articleTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true, isIndexed: true);
    _articleBody = CreateField(_stringFieldType.Id, "Body", isInvariant: false, isIndexed: true);
    _articleSummary = CreateField(_stringFieldType.Id, "Summary", isInvariant: false, isIndexed: false);
    _articleType.SetField(_articleTitle, Context.Timestamp, Context.Party);
    _articleType.SetField(_articleBody, Context.Timestamp, Context.Party);
    _articleType.SetField(_articleSummary, Context.Timestamp, Context.Party);

    await _contentTypeRepository.SaveAsync([_pageType, _articleType]);
  }

  [Fact(DisplayName = "It should create FieldIndex rows when an invariant content is created.")]
  public async Task Given_IndexedInvariantFieldValues_When_Create_Then_FieldIndexCreated()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "home")
    {
      FieldValues = { [_pageTitle.UniqueName.Value] = " Home " }
    });

    FieldIndexEntity index = Assert.Single(await LoadFieldIndexesAsync(content.Id));
    Assert.Equal(ContentStatus.Latest, index.Status);
    Assert.Null(index.LanguageId);
    Assert.Equal("Home", index.String);
    Assert.Equal(_pageTitle.Id, index.FieldDefinition!.Id);
    Assert.Equal(content.Id, index.Content!.Id);
  }

  [Fact(DisplayName = "It should create FieldIndex rows when a content locale is created.")]
  public async Task Given_IndexedLocaleFieldValues_When_Create_Then_FieldIndexCreated()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "clean-architecture")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Clean Architecture",
        [_articleBody.UniqueName.Value] = "An indexed body.",
        [_articleSummary.UniqueName.Value] = "Not indexed."
      }
    });

    FieldIndexEntity[] indices = await LoadFieldIndexesAsync(content.Id);
    Assert.Equal(2, indices.Length);

    FieldIndexEntity invariant = Assert.Single(indices, x => x.LanguageId is null);
    Assert.Equal("Clean Architecture", invariant.String);
    Assert.Equal(_articleTitle.Id, invariant.FieldDefinition!.Id);

    FieldIndexEntity locale = Assert.Single(indices, x => x.LanguageId is not null);
    Assert.Equal(_english.EntityId, locale.Language!.Id);
    Assert.Equal("An indexed body.", locale.String);
    Assert.Equal(_articleBody.Id, locale.FieldDefinition!.Id);

    Assert.DoesNotContain(indices, x => x.FieldDefinition!.Id == _articleSummary.Id);
  }

  [Fact(DisplayName = "It should create FieldIndex rows when a new locale is added to existing content.")]
  public async Task Given_ExistingContent_When_SaveNewLocale_Then_FieldIndexCreated()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "hexagonal")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Hexagonal",
        [_articleBody.UniqueName.Value] = "English body."
      }
    });

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("architecture-hexagonale")
    {
      FieldValues = { [_articleBody.UniqueName.Value] = "Corps français." }
    }, _french.Locale.Code);

    FieldIndexEntity[] indices = await LoadFieldIndexesAsync(content.Id);
    Assert.Equal(3, indices.Length);
    Assert.Contains(indices, x => x.LanguageId is null && x.String == "Hexagonal");
    Assert.Contains(indices, x => x.LanguageId is not null && x.Language!.Id == _english.EntityId && x.String == "English body.");
    Assert.Contains(indices, x => x.LanguageId is not null && x.Language!.Id == _french.EntityId && x.String == "Corps français.");
  }

  [Fact(DisplayName = "It should update FieldIndex rows when an invariant is modified.")]
  public async Task Given_IndexedInvariant_When_SaveLocale_Then_FieldIndexUpdated()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "about")
    {
      FieldValues = { [_pageTitle.UniqueName.Value] = "About" }
    });

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("about")
    {
      FieldValues = { [_pageTitle.UniqueName.Value] = "About Us" }
    });

    FieldIndexEntity index = Assert.Single(await LoadFieldIndexesAsync(content.Id));
    Assert.Equal("About Us", index.String);
    Assert.Equal(ContentStatus.Latest, index.Status);
  }

  [Fact(DisplayName = "It should update FieldIndex rows when a locale is modified.")]
  public async Task Given_IndexedLocale_When_SaveLocale_Then_FieldIndexUpdated()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "onion")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "Onion",
        [_articleBody.UniqueName.Value] = "Old body."
      }
    });

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("onion")
    {
      FieldValues = { [_articleBody.UniqueName.Value] = "New body." }
    }, _english.Locale.Code);

    FieldIndexEntity locale = Assert.Single(
      await LoadFieldIndexesAsync(content.Id),
      x => x.LanguageId is not null);
    Assert.Equal("New body.", locale.String);
  }

  [Fact(DisplayName = "It should remove FieldIndex rows when an indexed field value is cleared on save.")]
  public async Task Given_IndexedFieldValue_When_ClearedOnSave_Then_FieldIndexRemoved()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_pageType.UniqueName.Value, "contact")
    {
      FieldValues = { [_pageTitle.UniqueName.Value] = "Contact" }
    });
    Assert.Single(await LoadFieldIndexesAsync(content.Id));

    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("contact"));

    Assert.Empty(await LoadFieldIndexesAsync(content.Id));
  }

  [Fact(DisplayName = "It should cascade-delete FieldIndex rows when a content locale is removed.")]
  public async Task Given_IndexedLocale_When_DeleteLocale_Then_FieldIndexCascaded()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "ddd")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "DDD",
        [_articleBody.UniqueName.Value] = "English body."
      }
    });
    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("conception-domaine")
    {
      FieldValues = { [_articleBody.UniqueName.Value] = "Corps français." }
    }, _french.Locale.Code);

    Assert.Equal(3, (await LoadFieldIndexesAsync(content.Id)).Length);

    await _contentService.DeleteAsync(content.Id, _french.Locale.Code);

    FieldIndexEntity[] indices = await LoadFieldIndexesAsync(content.Id);
    Assert.Equal(2, indices.Length);
    Assert.DoesNotContain(indices, x => x.Language?.Id == _french.EntityId);
    Assert.Contains(indices, x => x.LanguageId is null);
    Assert.Contains(indices, x => x.Language?.Id == _english.EntityId);
  }

  [Fact(DisplayName = "It should cascade-delete all FieldIndex rows when a content is deleted.")]
  public async Task Given_IndexedContent_When_DeleteContent_Then_FieldIndexCascaded()
  {
    ContentDto content = await _contentService.CreateAsync(new CreateContentPayload(_articleType.UniqueName.Value, "cqrs")
    {
      Language = _english.Locale.Code,
      FieldValues =
      {
        [_articleTitle.UniqueName.Value] = "CQRS",
        [_articleBody.UniqueName.Value] = "English body."
      }
    });
    await _contentService.SaveLocaleAsync(content.Id, new SaveContentLocalePayload("cqrs-fr")
    {
      FieldValues = { [_articleBody.UniqueName.Value] = "Corps français." }
    }, _french.Locale.Code);

    Assert.Equal(3, (await LoadFieldIndexesAsync(content.Id)).Length);

    await _contentService.DeleteAsync(content.Id);

    Assert.Empty(await LoadFieldIndexesAsync(content.Id));
    Assert.Empty(await _database.FieldIndex.AsNoTracking().Where(x => x.Content!.Id == content.Id).ToArrayAsync());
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

  private static FieldDefinition CreateField(FieldTypeId fieldTypeId, string uniqueName, bool isInvariant, bool isIndexed)
  {
    return new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldTypeId)
      .WithUniqueName(uniqueName)
      .WithDisplayName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithIsIndexed(isIndexed)
      .Build();
  }
}
