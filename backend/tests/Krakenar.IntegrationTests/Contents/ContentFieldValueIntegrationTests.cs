using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class ContentFieldValueIntegrationTests : IntegrationTests
{
  private readonly IContentRepository _contentRepository;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly ILanguageRepository _languageRepository;

  private FieldType _stringFieldType = null!;
  private ContentType _pageType = null!;
  private ContentType _articleType = null!;
  private Language _english = null!;
  private FieldDefinition _pageTitle = null!;
  private FieldDefinition _pageSlug = null!;
  private FieldDefinition _articleTitle = null!;
  private FieldDefinition _articleBody = null!;

  public ContentFieldValueIntegrationTests()
  {
    _contentRepository = ServiceProvider.GetRequiredService<IContentRepository>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _fieldTypeRepository = ServiceProvider.GetRequiredService<IFieldTypeRepository>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _english = new Language(LanguageId.NewId(Context.RealmId), new Locale("en"), isDefault: true, Context.Timestamp, Context.Party);
    await _languageRepository.SaveAsync(_english);

    _stringFieldType = new(
      FieldTypeId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, "string"),
      new StringSettings(minimumLength: 1, maximumLength: 20),
      Context.Timestamp,
      Context.Party);
    await _fieldTypeRepository.SaveAsync(_stringFieldType);

    _pageType = CreateContentType("page", isInvariant: true);
    _pageTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true, isRequired: true);
    _pageSlug = CreateField(_stringFieldType.Id, "Slug", isInvariant: true, isUnique: true);
    _pageType.SetField(_pageTitle, Context.Timestamp, Context.Party);
    _pageType.SetField(_pageSlug, Context.Timestamp, Context.Party);

    _articleType = CreateContentType("article", isInvariant: false);
    _articleTitle = CreateField(_stringFieldType.Id, "Title", isInvariant: true, isRequired: true);
    _articleBody = CreateField(_stringFieldType.Id, "Body", isInvariant: false);
    _articleType.SetField(_articleTitle, Context.Timestamp, Context.Party);
    _articleType.SetField(_articleBody, Context.Timestamp, Context.Party);

    await _contentTypeRepository.SaveAsync([_pageType, _articleType]);
  }

  [Fact(DisplayName = "It should persist and return field values when creating invariant content.")]
  public async Task Given_InvariantFieldValues_When_Create_Then_PersistedAndReturned()
  {
    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "home")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = " Home ",
        [_pageSlug.Id.ToString()] = "home"
      }
    };

    ContentDto content = (await _contentService.CreateOrReplaceAsync(payload)).Content;

    Assert.Equal("Home", content.Invariant.FieldValues[_pageTitle.Id]);
    Assert.Equal("home", content.Invariant.FieldValues[_pageSlug.Id]);
    Assert.Empty(content.Locales);

    ContentDto? read = await _contentService.ReadAsync(content.Id);
    Assert.NotNull(read);
    Assert.Equal("Home", read.Invariant.FieldValues[_pageTitle.Id]);
    Assert.Equal("home", read.Invariant.FieldValues[_pageSlug.Id]);

    Content? persisted = await _contentRepository.LoadAsync(new ContentId(Context.RealmId, content.Id));
    Assert.NotNull(persisted);
    Assert.Equal("Home", persisted.Invariant.FieldValues[_pageTitle.Id].Value);
    Assert.Equal("home", persisted.Invariant.FieldValues[_pageSlug.Id].Value);
  }

  [Fact(DisplayName = "It should persist invariant and locale field values when creating localized content.")]
  public async Task Given_LocalizedFieldValues_When_Create_Then_PersistedAndReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, "clean-architecture")
    {
      FieldValues = { [_articleTitle.UniqueName.Value] = "Clean Architecture" }
    })).Content;
    ContentDto content = await _contentService.SaveLocaleAsync(created.Id, _english.Locale.Code, new SaveContentLocalePayload("clean-architecture")
    {
      FieldValues = { [_articleBody.UniqueName.Value] = "An article body." }
    });

    Assert.Equal("Clean Architecture", content.Invariant.FieldValues[_articleTitle.Id]);
    Assert.DoesNotContain(_articleBody.Id, content.Invariant.FieldValues.Keys);

    ContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(_english.EntityId, locale.Language?.Id);
    Assert.Equal("An article body.", locale.FieldValues[_articleBody.Id]);
    Assert.DoesNotContain(_articleTitle.Id, locale.FieldValues.Keys);

    ContentDto? read = await _contentService.ReadAsync(content.Id);
    Assert.NotNull(read);
    Assert.Equal("Clean Architecture", read.Invariant.FieldValues[_articleTitle.Id]);
    Assert.Equal("An article body.", Assert.Single(read.Locales).FieldValues[_articleBody.Id]);
  }

  [Fact(DisplayName = "It should replace field values when replacing invariant content.")]
  public async Task Given_ExistingContent_When_Replace_Then_FieldValuesReplaced()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "About",
        [_pageSlug.UniqueName.Value] = "about"
      }
    })).Content;

    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "about")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "About Us",
        [_pageSlug.UniqueName.Value] = "about-us"
      }
    };

    CreateOrReplaceContentResult result = await _contentService.CreateOrReplaceAsync(payload, created.Id);
    Assert.False(result.Created);
    ContentDto content = result.Content;

    Assert.Equal("About Us", content.Invariant.FieldValues[_pageTitle.Id]);
    Assert.Equal("about-us", content.Invariant.FieldValues[_pageSlug.Id]);

    ContentDto? read = await _contentService.ReadAsync(created.Id);
    Assert.NotNull(read);
    Assert.Equal("About Us", read.Invariant.FieldValues[_pageTitle.Id]);
    Assert.Equal("about-us", read.Invariant.FieldValues[_pageSlug.Id]);
  }

  [Fact(DisplayName = "It should replace locale field values when saving a content locale.")]
  public async Task Given_ExistingLocale_When_SaveLocale_Then_FieldValuesReplaced()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, "hexagonal")
    {
      FieldValues = { [_articleTitle.UniqueName.Value] = "Hexagonal" }
    })).Content;
    await _contentService.SaveLocaleAsync(created.Id, _english.Locale.Code, new SaveContentLocalePayload("hexagonal")
    {
      FieldValues = { [_articleBody.UniqueName.Value] = "Old body." }
    });

    ContentDto content = await _contentService.SaveLocaleAsync(created.Id, _english.Locale.Code, new SaveContentLocalePayload("hexagonal")
    {
      FieldValues = { [_articleBody.UniqueName.Value] = "New body." }
    });

    ContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal("New body.", locale.FieldValues[_articleBody.Id]);
    Assert.Equal("Hexagonal", content.Invariant.FieldValues[_articleTitle.Id]);

    ContentDto? read = await _contentService.ReadAsync(created.Id);
    Assert.NotNull(read);
    Assert.Equal("New body.", Assert.Single(read.Locales).FieldValues[_articleBody.Id]);
  }

  [Fact(DisplayName = "It should return field values when searching content locales.")]
  public async Task Given_FieldValues_When_SearchLocales_Then_Returned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "search-me")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "Search Me",
        [_pageSlug.UniqueName.Value] = "search-me"
      }
    })).Content;

    SearchResults<ContentLocaleDto> results = await _contentService.SearchLocalesAsync(new SearchContentLocalesPayload
    {
      ContentTypeId = _pageType.EntityId,
      Ids = [created.Id],
      Limit = 10
    });

    ContentLocaleDto locale = Assert.Single(results.Items);
    Assert.Equal("Search Me", locale.FieldValues[_pageTitle.Id]);
    Assert.Equal("search-me", locale.FieldValues[_pageSlug.Id]);
  }

  [Fact(DisplayName = "It should allow creating a draft without a required field value.")]
  public async Task Given_MissingRequiredField_When_CreateDraft_Then_Created()
  {
    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "draft")
    {
      FieldValues =
      {
        [_pageSlug.UniqueName.Value] = "draft"
      }
    };

    ContentDto content = (await _contentService.CreateOrReplaceAsync(payload)).Content;

    Assert.DoesNotContain(_pageTitle.Id, content.Invariant.FieldValues.Keys);
    Assert.Equal("draft", content.Invariant.FieldValues[_pageSlug.Id]);
  }

  [Fact(DisplayName = "It should throw ValidationException when a field is undefined.")]
  public async Task Given_UndefinedField_When_Create_Then_ValidationException()
  {
    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "home")
    {
      FieldValues = { ["Missing"] = "value" }
    };

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(() => _contentService.CreateOrReplaceAsync(payload));

    Assert.Contains(exception.Errors, error => error is UndefinedFieldFailure && error.ErrorCode == "FieldDefinitionValidator");
  }

  [Fact(DisplayName = "It should throw ValidationException when a field value violates field type settings.")]
  public async Task Given_InvalidFieldValue_When_Create_Then_ValidationException()
  {
    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "home")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = new string('x', 21),
        [_pageSlug.UniqueName.Value] = "home"
      }
    };

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(() => _contentService.CreateOrReplaceAsync(payload));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "It should throw FieldValueConflictException when a unique field value conflicts.")]
  public async Task Given_UniqueFieldConflict_When_Create_Then_FieldValueConflictException()
  {
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "first")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "First",
        [_pageSlug.UniqueName.Value] = "shared-slug"
      }
    });

    CreateOrReplaceContentPayload payload = new(_pageType.UniqueName.Value, "second")
    {
      FieldValues =
      {
        [_pageTitle.UniqueName.Value] = "Second",
        [_pageSlug.UniqueName.Value] = "shared-slug"
      }
    };

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _contentService.CreateOrReplaceAsync(payload));

    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    IEnumerable<FieldConflictFailure> errors = Assert.IsAssignableFrom<IEnumerable<FieldConflictFailure>>(exception.Data["Errors"]);
    Assert.Contains(errors, error => error.ErrorCode == "UniqueFieldValidator");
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

  private static FieldDefinition CreateField(FieldTypeId fieldTypeId, string uniqueName, bool isInvariant, bool isRequired = false, bool isUnique = false)
  {
    return new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldTypeId)
      .WithUniqueName(uniqueName)
      .WithDisplayName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithIsRequired(isRequired)
      .WithIsUnique(isUnique)
      .Build();
  }
}
