using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Contracts.Localization;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Events;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore.Entities;
using Logitar;

namespace Krakenar.EntityFrameworkCore;

[Trait(Traits.Category, Categories.Unit)]
public class PublishedMapperTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "ToContent: it should map the content type and published locales.")]
  public void Given_PublishedLocales_When_ToContent_Then_Mapped()
  {
    PublishedGraph graph = CreatePublishedArticle();
    PublishedMapper mapper = new();

    PublishedContentDto dto = mapper.ToContent(graph.Published, mapLocales: true);

    Assert.Equal(graph.Content.EntityId, dto.Id);
    Assert.Equal(graph.ContentType.EntityId, dto.ContentType.Id);
    Assert.Equal(graph.ContentType.UniqueName.Value, dto.ContentType.UniqueName);
    Assert.Equal(graph.ContentType.DisplayName?.Value, dto.ContentType.DisplayName);
    Assert.Equal(graph.ContentType.Description?.Value, dto.ContentType.Description);
    Assert.False(dto.ContentType.IsInvariant);
    Assert.NotNull(dto.Invariant);
    Assert.Equal("clean-architecture", dto.Invariant.UniqueName);
    Assert.Null(dto.Invariant.Language);
    Assert.Null(dto.Invariant.Content);
    PublishedContentLocaleDto locale = Assert.Single(dto.Locales);
    Assert.Equal("clean-architecture", locale.UniqueName);
    Assert.NotNull(locale.Language);
    Assert.Equal(graph.Language!.EntityId, locale.Language.Id);
    Assert.True(locale.Language.IsDefault);
    Assert.Equal("en", locale.Language.Locale.Code);
    Assert.Null(locale.Content);
  }

  [Fact(DisplayName = "ToContent: it should omit locales when mapLocales is false.")]
  public void Given_MapLocalesFalse_When_ToContent_Then_LocalesOmitted()
  {
    PublishedGraph graph = CreatePublishedPage();
    PublishedMapper mapper = new();

    PublishedContentDto dto = mapper.ToContent(graph.Published, mapLocales: false);

    Assert.Equal(graph.Content.EntityId, dto.Id);
    Assert.Equal(graph.ContentType.EntityId, dto.ContentType.Id);
    Assert.True(dto.ContentType.IsInvariant);
    Assert.Null(dto.Invariant);
    Assert.Empty(dto.Locales);
  }

  [Fact(DisplayName = "ToContentLocale: it should map the parent content without nested locales.")]
  public void Given_MapContent_When_ToContentLocale_Then_ParentContentMapped()
  {
    PublishedGraph graph = CreatePublishedPage();
    PublishedContentEntity source = Assert.Single(graph.Published);
    PublishedMapper mapper = new();

    PublishedContentLocaleDto dto = mapper.ToContentLocale(source, mapContent: true);

    Assert.Equal("about", dto.UniqueName);
    Assert.Equal("About", dto.DisplayName);
    Assert.Equal("The about page.", dto.Description);
    Assert.Null(dto.Language);
    Assert.NotNull(dto.Content);
    Assert.Equal(graph.Content.EntityId, dto.Content.Id);
    Assert.Equal(graph.ContentType.EntityId, dto.Content.ContentType.Id);
    Assert.Null(dto.Content.Invariant);
    Assert.Empty(dto.Content.Locales);
  }

  [Fact(DisplayName = "ToContentLocale: it should map a known publisher.")]
  public void Given_KnownActor_When_ToContentLocale_Then_ActorMapped()
  {
    ActorId actorId = new(ActorType.User, Guid.NewGuid());
    ActorDto actor = new() { Id = actorId.Id, Type = ActorType.User, DisplayName = "admin" };
    PublishedGraph graph = CreatePublishedPage(new ActingParty(actorId, Subject: null));
    PublishedMapper mapper = new([new KeyValuePair<ActorId, ActorDto>(actorId, actor)]);

    PublishedContentLocaleDto dto = mapper.ToContentLocale(Assert.Single(graph.Published), mapContent: false);

    Assert.Equal(actor.Id, dto.PublishedBy.Id);
    Assert.Equal("admin", dto.PublishedBy.DisplayName);
    Assert.Equal(DateTimeKind.Utc, dto.PublishedOn.Kind);
  }

  [Fact(DisplayName = "ToContentLocale: it should fall back to the system actor when the publisher is unknown.")]
  public void Given_UnknownActor_When_ToContentLocale_Then_SystemActorReturned()
  {
    ActorId actorId = new(ActorType.User, Guid.NewGuid());
    PublishedGraph graph = CreatePublishedPage(new ActingParty(actorId, Subject: null));
    PublishedMapper mapper = new();

    PublishedContentLocaleDto dto = mapper.ToContentLocale(Assert.Single(graph.Published), mapContent: false);

    Assert.Equal(Guid.Empty, dto.PublishedBy.Id);
    Assert.Equal("System", dto.PublishedBy.DisplayName);
  }

  [Theory(DisplayName = "ToContentLocale: it should convert the publication timestamp to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_PublishedOnKind_When_ToContentLocale_Then_PublishedOnUtc(DateTimeKind kind)
  {
    PublishedGraph graph = CreatePublishedPage();
    PublishedContentEntity source = Assert.Single(graph.Published);
    DateTime publishedOn = DateTime.SpecifyKind(new DateTime(2026, 6, 15, 12, 0, 0), kind);
    SetPublishedOn(source, publishedOn);

    PublishedContentLocaleDto dto = new PublishedMapper().ToContentLocale(source, mapContent: false);

    Assert.Equal(publishedOn.AsUniversalTime(), dto.PublishedOn);
    Assert.Equal(DateTimeKind.Utc, dto.PublishedOn.Kind);
  }

  [Fact(DisplayName = "ToContent: it should throw ArgumentException when the content is missing.")]
  public void Given_MissingContent_When_ToContent_Then_ArgumentException()
  {
    PublishedGraph graph = CreatePublishedPage();
    PublishedContentEntity source = Assert.Single(graph.Published);
    SetContent(source, content: null);

    ArgumentException exception = Assert.Throws<ArgumentException>(() => new PublishedMapper().ToContent([source], mapLocales: true));

    Assert.Equal("sources", exception.ParamName);
  }

  [Fact(DisplayName = "ToContent: it should throw ArgumentException when the content type is missing.")]
  public void Given_MissingContentType_When_ToContent_Then_ArgumentException()
  {
    PublishedGraph graph = CreatePublishedPage();
    PublishedContentEntity source = Assert.Single(graph.Published);
    SetContentType(source.Content!, contentType: null);

    ArgumentException exception = Assert.Throws<ArgumentException>(() => new PublishedMapper().ToContent([source], mapLocales: true));

    Assert.Null(exception.ParamName);
    Assert.Contains("content type is required", exception.Message);
  }

  [Fact(DisplayName = "ToContentLocale: it should throw ArgumentException when the language identifier is set without a language.")]
  public void Given_MissingLanguage_When_ToContentLocale_Then_ArgumentException()
  {
    PublishedGraph graph = CreatePublishedArticle();
    PublishedContentEntity source = graph.Published.Single(x => x.LanguageId.HasValue);
    SetLanguage(source, language: null);

    ArgumentException exception = Assert.Throws<ArgumentException>(() => new PublishedMapper().ToContentLocale(source, mapContent: false));

    Assert.Equal("source", exception.ParamName);
  }

  [Fact(DisplayName = "ToContent: it should throw InvalidOperationException when sources belong to different contents.")]
  public void Given_DifferentContents_When_ToContent_Then_InvalidOperationException()
  {
    PublishedContentEntity first = Assert.Single(CreatePublishedPage(uniqueName: "about").Published);
    PublishedContentEntity second = Assert.Single(CreatePublishedPage(uniqueName: "home").Published);

    Assert.Throws<InvalidOperationException>(() => new PublishedMapper().ToContent([first, second], mapLocales: true));
  }

  [Fact(DisplayName = "ToContent: it should throw InvalidOperationException when no source is provided.")]
  public void Given_EmptySources_When_ToContent_Then_InvalidOperationException()
  {
    Assert.Throws<InvalidOperationException>(() => new PublishedMapper().ToContent([], mapLocales: true));
  }

  [Fact(DisplayName = "ToContentType: it should copy the published content-type fields.")]
  public void Given_ContentType_When_ToContentType_Then_FieldsCopied()
  {
    PublishedGraph graph = CreatePublishedPage();

    PublishedContentTypeDto dto = PublishedMapper.ToContentType(graph.ContentTypeEntity);

    Assert.Equal(graph.ContentType.EntityId, dto.Id);
    Assert.True(dto.IsInvariant);
    Assert.Equal("page", dto.UniqueName);
    Assert.Equal("Page", dto.DisplayName);
    Assert.Equal("Site pages.", dto.Description);
    Assert.Equal(0, dto.FieldCount);
    Assert.Empty(dto.Fields);
  }

  [Fact(DisplayName = "ToContentType: it should map field definitions in order.")]
  public void Given_FieldDefinitions_When_ToContentType_Then_FieldsMapped()
  {
    FieldType titleType = CreateFieldType("title-string", "Title String", new StringSettings(1, 80, "^[A-Z]"));
    FieldType featuredType = CreateFieldType("featured", "Featured", new BooleanSettings());
    ContentType contentType = new ContentTypeBuilder()
      .WithUniqueName("page")
      .WithIsInvariant()
      .WithDisplayName("Page")
      .Build();
    FieldDefinition title = new FieldDefinitionBuilder()
      .WithFieldTypeId(titleType.Id)
      .WithUniqueName("Title")
      .WithDisplayName("Title")
      .WithDescription("The page title.")
      .WithPlaceholder("Enter a title")
      .WithIsInvariant()
      .WithIsRequired()
      .WithIsIndexed()
      .Build();
    FieldDefinition featured = new FieldDefinitionBuilder()
      .WithFieldTypeId(featuredType.Id)
      .WithUniqueName("Featured")
      .WithIsInvariant()
      .WithIsUnique()
      .Build();
    contentType.SetField(title);
    contentType.SetField(featured);

    ContentTypeEntity entity = CreateContentTypeEntity(contentType, CreateFieldTypeEntity(titleType), CreateFieldTypeEntity(featuredType));
    PublishedContentTypeDto dto = PublishedMapper.ToContentType(entity);

    Assert.Equal(2, dto.FieldCount);
    Assert.Equal(2, dto.Fields.Count);
    PublishedFieldDefinitionDto mappedTitle = dto.Fields[0];
    Assert.Equal(title.Id, mappedTitle.Id);
    Assert.Equal(0, mappedTitle.Order);
    Assert.Equal("Title", mappedTitle.UniqueName);
    Assert.Equal("Title", mappedTitle.DisplayName);
    Assert.Equal("The page title.", mappedTitle.Description);
    Assert.Equal("Enter a title", mappedTitle.Placeholder);
    Assert.True(mappedTitle.IsInvariant);
    Assert.True(mappedTitle.IsRequired);
    Assert.True(mappedTitle.IsIndexed);
    Assert.False(mappedTitle.IsUnique);
    Assert.Equal(titleType.EntityId, mappedTitle.FieldType.Id);
    Assert.Equal("title-string", mappedTitle.FieldType.UniqueName);
    Assert.Equal(DataType.String, mappedTitle.FieldType.DataType);
    Assert.Equal(1, mappedTitle.FieldType.String?.MinimumLength);
    Assert.Equal(80, mappedTitle.FieldType.String?.MaximumLength);
    Assert.Equal("^[A-Z]", mappedTitle.FieldType.String?.Pattern);
    PublishedFieldDefinitionDto mappedFeatured = dto.Fields[1];
    Assert.Equal(featured.Id, mappedFeatured.Id);
    Assert.Equal(1, mappedFeatured.Order);
    Assert.Equal("Featured", mappedFeatured.UniqueName);
    Assert.True(mappedFeatured.IsUnique);
    Assert.Equal(featuredType.EntityId, mappedFeatured.FieldType.Id);
    Assert.Equal(DataType.Boolean, mappedFeatured.FieldType.DataType);
    Assert.NotNull(mappedFeatured.FieldType.Boolean);
  }

  [Fact(DisplayName = "ToFieldDefinition: it should throw ArgumentException when the field type is missing.")]
  public void Given_MissingFieldType_When_ToFieldDefinition_Then_ArgumentException()
  {
    FieldType fieldType = CreateFieldType("string", "String", new StringSettings());
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("page").WithIsInvariant().Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithFieldTypeId(fieldType.Id).WithUniqueName("Title").WithIsInvariant().Build();
    contentType.SetField(field);
    ContentTypeEntity entity = CreateContentTypeEntity(contentType, CreateFieldTypeEntity(fieldType));
    FieldDefinitionEntity source = Assert.Single(entity.Fields);
    SetFieldType(source, fieldType: null);

    ArgumentException exception = Assert.Throws<ArgumentException>(() => PublishedMapper.ToFieldDefinition(source));

    Assert.Equal("source", exception.ParamName);
  }

  [Fact(DisplayName = "ToFieldType: it should copy the published field-type identity and names.")]
  public void Given_FieldType_When_ToFieldType_Then_IdentityCopied()
  {
    FieldType fieldType = CreateFieldType("string", "String", new StringSettings(2, 40, null), "A string field.");
    FieldTypeEntity entity = CreateFieldTypeEntity(fieldType);

    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(entity);

    Assert.Equal(fieldType.EntityId, dto.Id);
    Assert.Equal("string", dto.UniqueName);
    Assert.Equal("String", dto.DisplayName);
    Assert.Equal("A string field.", dto.Description);
    Assert.Equal(DataType.String, dto.DataType);
    Assert.Equal(2, dto.String?.MinimumLength);
    Assert.Equal(40, dto.String?.MaximumLength);
    Assert.Null(dto.Boolean);
  }

  [Fact(DisplayName = "ToFieldType: it should deserialize Boolean settings.")]
  public void Given_BooleanSettings_When_ToFieldType_Then_BooleanMapped()
  {
    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(CreateFieldTypeEntity(CreateFieldType("boolean", "Boolean", new BooleanSettings())));

    Assert.Equal(DataType.Boolean, dto.DataType);
    Assert.NotNull(dto.Boolean);
    Assert.Null(dto.String);
  }

  [Fact(DisplayName = "ToFieldType: it should deserialize DateTime settings.")]
  public void Given_DateTimeSettings_When_ToFieldType_Then_DateTimeMapped()
  {
    DateTime minimum = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    DateTime maximum = new(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc);
    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(CreateFieldTypeEntity(CreateFieldType("when", "When", new DateTimeSettings(minimum, maximum))));

    Assert.Equal(DataType.DateTime, dto.DataType);
    Assert.Equal(minimum, dto.DateTime?.MinimumValue);
    Assert.Equal(maximum, dto.DateTime?.MaximumValue);
    Assert.Equal(DateTimeKind.Utc, dto.DateTime?.MinimumValue?.Kind);
    Assert.Equal(DateTimeKind.Utc, dto.DateTime?.MaximumValue?.Kind);
  }

  [Fact(DisplayName = "ToFieldType: it should deserialize Number settings.")]
  public void Given_NumberSettings_When_ToFieldType_Then_NumberMapped()
  {
    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(CreateFieldTypeEntity(CreateFieldType("score", "Score", new NumberSettings(0, 10, 0.5))));

    Assert.Equal(DataType.Number, dto.DataType);
    Assert.Equal(0, dto.Number?.MinimumValue);
    Assert.Equal(10, dto.Number?.MaximumValue);
    Assert.Equal(0.5, dto.Number?.Step);
  }

  [Fact(DisplayName = "ToFieldType: it should deserialize RelatedContent settings.")]
  public void Given_RelatedContentSettings_When_ToFieldType_Then_RelatedContentMapped()
  {
    Guid contentTypeId = Guid.NewGuid();
    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(CreateFieldTypeEntity(CreateFieldType("author", "Author", new RelatedContentSettings(contentTypeId, isMultiple: true))));

    Assert.Equal(DataType.RelatedContent, dto.DataType);
    Assert.Equal(contentTypeId, dto.RelatedContent?.ContentTypeId);
    Assert.True(dto.RelatedContent?.IsMultiple);
  }

  [Fact(DisplayName = "ToFieldType: it should deserialize RichText settings.")]
  public void Given_RichTextSettings_When_ToFieldType_Then_RichTextMapped()
  {
    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(CreateFieldTypeEntity(CreateFieldType("body", "Body", new RichTextSettings("text/html", 1, 500))));

    Assert.Equal(DataType.RichText, dto.DataType);
    Assert.Equal("text/html", dto.RichText?.ContentType);
    Assert.Equal(1, dto.RichText?.MinimumLength);
    Assert.Equal(500, dto.RichText?.MaximumLength);
  }

  [Fact(DisplayName = "ToFieldType: it should deserialize Select settings.")]
  public void Given_SelectSettings_When_ToFieldType_Then_SelectMapped()
  {
    SelectSettings settings = new([new SelectOption("Draft", "draft", "Draft", isDisabled: true), new SelectOption("Live", "live")], isMultiple: true);
    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(CreateFieldTypeEntity(CreateFieldType("status", "Status", settings)));

    Assert.Equal(DataType.Select, dto.DataType);
    Assert.True(dto.Select?.IsMultiple);
    Assert.Equal(2, dto.Select?.Options.Count);
    Assert.Equal("Draft", dto.Select?.Options[0].Text);
    Assert.Equal("draft", dto.Select?.Options[0].Value);
    Assert.True(dto.Select?.Options[0].IsDisabled);
    Assert.Equal("Live", dto.Select?.Options[1].Text);
  }

  [Fact(DisplayName = "ToFieldType: it should deserialize Tags settings.")]
  public void Given_TagsSettings_When_ToFieldType_Then_TagsMapped()
  {
    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(CreateFieldTypeEntity(CreateFieldType("tags", "Tags", new TagsSettings())));

    Assert.Equal(DataType.Tags, dto.DataType);
    Assert.NotNull(dto.Tags);
  }

  [Fact(DisplayName = "ToFieldType: it should leave settings unset when the entity has none.")]
  public void Given_NoSettings_When_ToFieldType_Then_SettingsUnset()
  {
    FieldType fieldType = CreateFieldType("string", "String", new StringSettings());
    FieldTypeEntity entity = new(fieldType.Id, realmId: null, Assert.IsType<FieldTypeCreated>(fieldType.Changes.First()));

    PublishedFieldTypeDto dto = PublishedMapper.ToFieldType(entity);

    Assert.Equal(DataType.String, dto.DataType);
    Assert.Null(dto.String);
    Assert.Null(dto.Boolean);
  }

  [Fact(DisplayName = "ToFieldType: it should throw when the settings JSON is invalid.")]
  public void Given_InvalidSettingsJson_When_ToFieldType_Then_Throws()
  {
    FieldTypeEntity entity = CreateFieldTypeEntity(CreateFieldType("string", "String", new StringSettings()));
    SetFieldTypeSettings(entity, "{invalid");

    Assert.ThrowsAny<JsonException>(() => PublishedMapper.ToFieldType(entity));
  }

  [Fact(DisplayName = "ToFieldType: it should throw DataTypeNotSupportedException when settings exist for an unknown data type.")]
  public void Given_UnsupportedDataType_When_ToFieldType_Then_DataTypeNotSupportedException()
  {
    FieldTypeEntity entity = CreateFieldTypeEntity(CreateFieldType("string", "String", new StringSettings()));
    SetFieldTypeDataType(entity, (DataType)999);

    DataTypeNotSupportedException exception = Assert.Throws<DataTypeNotSupportedException>(() => PublishedMapper.ToFieldType(entity));

    Assert.Equal((DataType)999, exception.Data["AttemptedDataType"]);
  }

  [Fact(DisplayName = "ToLanguage: it should copy the published language fields.")]
  public void Given_Language_When_ToLanguage_Then_FieldsCopied()
  {
    Language language = new(LanguageId.NewId(null), new Locale("fr"), isDefault: false);
    LanguageEntity entity = new(language.Id, realmId: null, Assert.IsType<Core.Localization.Events.LanguageCreated>(language.Changes.Single()));

    PublishedLanguageDto dto = PublishedMapper.ToLanguage(entity);

    Assert.Equal(language.EntityId, dto.Id);
    Assert.False(dto.IsDefault);
    Assert.Equal("fr", dto.Locale.Code);
    Assert.Equal(new LocaleDto("fr").DisplayName, dto.Locale.DisplayName);
  }

  [Fact(DisplayName = "ToContentLocale: it should deserialize field values.")]
  public void Given_FieldValues_When_ToContentLocale_Then_Deserialized()
  {
    Guid fieldId = Guid.NewGuid();
    string value = _faker.Lorem.Word();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("page").WithIsInvariant().Build();
    Content content = new(
      ContentId.NewId(realmId: null),
      contentType,
      new ContentLocale(TestValues.UniqueName("about"), fieldValues: new Dictionary<Guid, FieldValue> { [fieldId] = new(value) }.AsReadOnly()));
    PublishedGraph graph = Publish(contentType, content, language: null);

    PublishedContentLocaleDto dto = new PublishedMapper().ToContentLocale(Assert.Single(graph.Published), mapContent: false);

    Assert.Equal(value, Assert.Single(dto.FieldValues).Value);
    Assert.Equal(fieldId, Assert.Single(dto.FieldValues).Key);
  }

  private static PublishedGraph CreatePublishedPage(ActingParty? party = null, string uniqueName = "about")
  {
    ContentType contentType = new ContentTypeBuilder()
      .WithUniqueName("page")
      .WithIsInvariant()
      .WithDisplayName("Page")
      .WithDescription("Site pages.")
      .Build();
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithUniqueName(uniqueName)
      .WithDisplayName(uniqueName == "about" ? "About" : "Home")
      .WithDescription(uniqueName == "about" ? "The about page." : "The home page.")
      .WithParty(party)
      .Build();
    return Publish(contentType, content, language: null, party);
  }

  private static PublishedGraph CreatePublishedArticle()
  {
    ContentType contentType = new ContentTypeBuilder()
      .WithUniqueName("article")
      .WithDisplayName("Article")
      .Build();
    Language language = new(LanguageId.NewId(null), new Locale("en"), isDefault: true);
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithLanguage(language)
      .WithUniqueName("clean-architecture")
      .WithDisplayName("The Clean Architecture")
      .WithDescription("An article.")
      .Build();
    return Publish(contentType, content, language);
  }

  private static PublishedGraph Publish(ContentType contentType, Content content, Language? language, ActingParty? party = null)
  {
    ContentTypeEntity contentTypeEntity = CreateContentTypeEntity(contentType);
    ContentEntity contentEntity = new(content.Id, contentTypeEntity, Assert.IsType<ContentCreated>(content.Changes.First()));
    LanguageEntity? languageEntity = null;
    if (language is not null)
    {
      languageEntity = new(language.Id, realmId: null, Assert.IsType<Core.Localization.Events.LanguageCreated>(language.Changes.Single()));
      foreach (ContentLocaleChanged changed in content.Changes.OfType<ContentLocaleChanged>())
      {
        contentEntity.Apply(languageEntity, changed);
      }
    }

    content.Publish(party: party);
    foreach (ContentLocalePublished published in content.Changes.OfType<ContentLocalePublished>())
    {
      contentEntity.Apply(published);
    }

    PublishedContentEntity[] publishedContents = contentEntity.Locales
      .Select(locale => locale.PublishedContent)
      .Where(published => published is not null)
      .Cast<PublishedContentEntity>()
      .ToArray();
    return new PublishedGraph(contentType, contentTypeEntity, content, language, publishedContents);
  }

  private static ContentTypeEntity CreateContentTypeEntity(ContentType contentType, params FieldTypeEntity[] fieldTypes)
  {
    ContentTypeEntity entity = new(contentType.Id, realmId: null, Assert.IsType<ContentTypeCreated>(contentType.Changes.First()));
    foreach (ContentTypeUpdated updated in contentType.Changes.OfType<ContentTypeUpdated>())
    {
      entity.Apply(updated);
    }
    foreach (ContentTypeFieldChanged changed in contentType.Changes.OfType<ContentTypeFieldChanged>())
    {
      FieldTypeEntity fieldType = Assert.Single(fieldTypes, x => x.Id == changed.Field.FieldTypeId.EntityId);
      entity.Apply(fieldType, changed);
    }
    return entity;
  }

  private static FieldType CreateFieldType(string uniqueName, string displayName, FieldTypeSettings settings, string? description = null)
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName(uniqueName), settings);
    fieldType.Update(
      new Optional<DisplayName>(new DisplayName(displayName)),
      description is null ? null : new Optional<Description>(new Description(description)));
    return fieldType;
  }

  private static FieldTypeEntity CreateFieldTypeEntity(FieldType fieldType)
  {
    FieldTypeEntity entity = new(fieldType.Id, realmId: null, Assert.IsType<FieldTypeCreated>(fieldType.Changes.First()));
    foreach (DomainEvent change in fieldType.Changes)
    {
      switch (change)
      {
        case FieldTypeBooleanSettingsChanged boolean:
          entity.Apply(boolean);
          break;
        case FieldTypeDateTimeSettingsChanged dateTime:
          entity.Apply(dateTime);
          break;
        case FieldTypeNumberSettingsChanged number:
          entity.Apply(number);
          break;
        case FieldTypeRelatedContentSettingsChanged relatedContent:
          entity.Apply(relatedContent);
          break;
        case FieldTypeRichTextSettingsChanged richText:
          entity.Apply(richText);
          break;
        case FieldTypeSelectSettingsChanged select:
          entity.Apply(select);
          break;
        case FieldTypeStringSettingsChanged @string:
          entity.Apply(@string);
          break;
        case FieldTypeTagsSettingsChanged tags:
          entity.Apply(tags);
          break;
        case FieldTypeUpdated updated:
          entity.Apply(updated);
          break;
      }
    }
    return entity;
  }

  private static void SetPublishedOn(PublishedContentEntity entity, DateTime publishedOn)
    => typeof(PublishedContentEntity).GetProperty(nameof(PublishedContentEntity.PublishedOn))!.SetValue(entity, publishedOn);

  private static void SetContent(PublishedContentEntity entity, ContentEntity? content)
    => typeof(PublishedContentEntity).GetProperty(nameof(PublishedContentEntity.Content))!.SetValue(entity, content);

  private static void SetContentType(ContentEntity entity, ContentTypeEntity? contentType)
    => typeof(ContentEntity).GetProperty(nameof(ContentEntity.ContentType))!.SetValue(entity, contentType);

  private static void SetLanguage(PublishedContentEntity entity, LanguageEntity? language)
    => typeof(PublishedContentEntity).GetProperty(nameof(PublishedContentEntity.Language))!.SetValue(entity, language);

  private static void SetFieldType(FieldDefinitionEntity entity, FieldTypeEntity? fieldType)
    => typeof(FieldDefinitionEntity).GetProperty(nameof(FieldDefinitionEntity.FieldType))!.SetValue(entity, fieldType);

  private static void SetFieldTypeSettings(FieldTypeEntity entity, string? settings)
    => typeof(FieldTypeEntity).GetProperty(nameof(FieldTypeEntity.Settings))!.SetValue(entity, settings);

  private static void SetFieldTypeDataType(FieldTypeEntity entity, DataType dataType)
    => typeof(FieldTypeEntity).GetProperty(nameof(FieldTypeEntity.DataType))!.SetValue(entity, dataType);

  private sealed record PublishedGraph(
    ContentType ContentType,
    ContentTypeEntity ContentTypeEntity,
    Content Content,
    Language? Language,
    PublishedContentEntity[] Published);
}
