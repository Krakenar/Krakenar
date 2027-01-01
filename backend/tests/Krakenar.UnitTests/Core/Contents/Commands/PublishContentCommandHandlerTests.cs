using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class PublishContentCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentManager> _contentManager = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<ILanguageManager> _languageManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly PublishContentCommandHandler _handler;

  public PublishContentCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new PublishContentCommandHandler(
      _applicationContext.Object,
      _contentManager.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _languageManager.Object,
      _permissionService.Object);

    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType?>(), _cancellationToken)).Returns(Task.CompletedTask);
    _contentRepository.Setup(x => x.LoadAsync(It.IsAny<ContentId>(), _cancellationToken)).ReturnsAsync((Content?)null);
  }

  [Fact(DisplayName = "HandleAsync: it should publish the invariant and every locale when language is omitted.")]
  public async Task Given_NoLanguage_When_HandleAsync_Then_AllPublished()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithLanguage(language).WithUniqueName("Home").Build();
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new PublishContentCommand(id, Language: null), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    _permissionService.Verify(x => x.CheckAsync(Actions.Publish, content, _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(content, null, _cancellationToken), Times.Once);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should treat a blank language as a full publish.")]
  public async Task Given_BlankLanguage_When_HandleAsync_Then_AllPublished()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("fr"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithLanguage(language).WithUniqueName("Home").Build();
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(new ContentDto { Id = id });

    await _handler.HandleAsync(new PublishContentCommand(id, "   "), _cancellationToken);

    Assert.True(content.IsInvariantPublished());
    Assert.True(content.IsLocalePublished(language.Id));
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Theory(DisplayName = "HandleAsync: it should publish only the invariant when language is invariant.")]
  [InlineData("invariant")]
  [InlineData("INVARIANT")]
  [InlineData("  invariant  ")]
  public async Task Given_InvariantLanguage_When_HandleAsync_Then_InvariantPublished(string language)
  {
    Guid id = _faker.Random.Guid();
    Language english = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithLanguage(english).WithUniqueName("Home").Build();
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new PublishContentCommand(id, language), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    Assert.Null(content.GetLocaleStatus(english.Id));
    Assert.False(content.IsLocalePublished(english.Id));
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentManager.Verify(x => x.SaveAsync(content, null, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should publish only the specified locale.")]
  public async Task Given_Language_When_HandleAsync_Then_LocalePublished()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithLanguage(language).WithUniqueName("Home").Build();
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new PublishContentCommand(id, "en"), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Null(content.GetInvariantStatus());
    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    _permissionService.Verify(x => x.CheckAsync(Actions.Publish, content, _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(content, null, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should republish an older published locale.")]
  public async Task Given_PublishedLocale_When_HandleAsync_Then_Latest()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithLanguage(language).WithUniqueName("Home").Build();
    content.PublishLocale(language);
    content.SetLocale(language, new ContentLocale(TestValues.UniqueName("About")));
    content.ClearChanges();
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(new ContentDto { Id = id });

    await _handler.HandleAsync(new PublishContentCommand(id, "en"), _cancellationToken);

    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
  }

  [Fact(DisplayName = "HandleAsync: it should still save when the locale is already Latest.")]
  public async Task Given_LatestLocale_When_HandleAsync_Then_Saved()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithLanguage(language).WithUniqueName("Home").Build();
    content.PublishLocale(language);
    content.ClearChanges();
    long version = content.Version;
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(new ContentDto { Id = id });

    await _handler.HandleAsync(new PublishContentCommand(id, "en"), _cancellationToken);

    Assert.Equal(version, content.Version);
    Assert.Empty(content.Changes);
    _contentManager.Verify(x => x.SaveAsync(content, null, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the content is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new PublishContentCommand(id, Language: null), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType?>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_MissingLanguage_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, Language.EntityType, "en", "Language"));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new PublishContentCommand(id, "en"), _cancellationToken));

    Assert.False(content.IsInvariantPublished());
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType?>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ContentLocaleNotFoundException when the locale does not exist.")]
  public async Task Given_MissingLocale_When_HandleAsync_Then_ContentLocaleNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);

    ContentLocaleNotFoundException exception = await Assert.ThrowsAsync<ContentLocaleNotFoundException>(
      () => _handler.HandleAsync(new PublishContentCommand(id, "en"), _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(language.EntityId, exception.Data["LanguageId"]);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType?>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ContentLocaleNotFoundException when publishing a language locale of an invariant content type.")]
  public async Task Given_InvariantContentType_When_PublishLocale_Then_ContentLocaleNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);

    ContentLocaleNotFoundException exception = await Assert.ThrowsAsync<ContentLocaleNotFoundException>(
      () => _handler.HandleAsync(new PublishContentCommand(id, "en"), _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(language.EntityId, exception.Data["LanguageId"]);
    _languageManager.Verify(x => x.FindAsync("en", "Language", _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType?>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
