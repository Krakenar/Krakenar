using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Localization;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;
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

  private PublishedGraph CreatePublishedPage(ActingParty? party = null, string uniqueName = "about")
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

  private PublishedGraph CreatePublishedArticle()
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

  private static ContentTypeEntity CreateContentTypeEntity(ContentType contentType)
  {
    ContentTypeEntity entity = new(contentType.Id, realmId: null, Assert.IsType<ContentTypeCreated>(contentType.Changes.First()));
    foreach (ContentTypeUpdated updated in contentType.Changes.OfType<ContentTypeUpdated>())
    {
      entity.Apply(updated);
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

  private sealed record PublishedGraph(
    ContentType ContentType,
    ContentTypeEntity ContentTypeEntity,
    Content Content,
    Language? Language,
    PublishedContentEntity[] Published);
}
