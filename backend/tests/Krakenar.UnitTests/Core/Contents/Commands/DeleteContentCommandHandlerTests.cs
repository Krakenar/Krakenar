using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteContentCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<ILanguageManager> _languageManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly DeleteContentCommandHandler _handler;

  public DeleteContentCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteContentCommandHandler(
      _applicationContext.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _languageManager.Object,
      _permissionService.Object);

    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentRepository.Setup(x => x.LoadAsync(It.IsAny<ContentId>(), _cancellationToken)).ReturnsAsync((Content?)null);
  }

  [Fact(DisplayName = "HandleAsync: it should delete the whole content when language is omitted.")]
  public async Task Given_NoLanguage_When_HandleAsync_Then_ContentDeleted()
  {
    Guid id = _faker.Random.Guid();
    Content content = new ContentBuilder().WithId(id).WithUniqueName("Home").Build();
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new DeleteContentCommand(id, Language: null), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(content.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, content, _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should remove a locale when language is provided.")]
  public async Task Given_Language_When_HandleAsync_Then_LocaleRemoved()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithId(id)
      .WithLanguage(language)
      .WithUniqueName("Home")
      .Build();
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new DeleteContentCommand(id, "en"), _cancellationToken);

    Assert.Same(dto, result);
    Assert.False(content.IsDeleted);
    Assert.False(content.HasLocale(language.Id));
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the content is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteContentCommand(id, Language: null), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should treat blank language as a full delete.")]
  public async Task Given_BlankLanguage_When_HandleAsync_Then_ContentDeleted()
  {
    Guid id = _faker.Random.Guid();
    Content content = new ContentBuilder().WithId(id).WithUniqueName("Home").Build();
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new DeleteContentCommand(id, "   "), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(content.IsDeleted);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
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

    var exception = await Assert.ThrowsAsync<ContentLocaleNotFoundException>(
      () => _handler.HandleAsync(new DeleteContentCommand(id, "en"), _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(language.EntityId, exception.Data["LanguageId"]);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ContentLocaleNotFoundException when deleting a language locale of an invariant content type.")]
  public async Task Given_InvariantContentType_When_DeleteLocale_Then_ContentLocaleNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);

    ContentLocaleNotFoundException exception = await Assert.ThrowsAsync<ContentLocaleNotFoundException>(
      () => _handler.HandleAsync(new DeleteContentCommand(id, "en"), _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(language.EntityId, exception.Data["LanguageId"]);
    _languageManager.Verify(x => x.FindAsync("en", "Language", _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_MissingLanguage_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    Content content = new ContentBuilder().WithId(id).WithUniqueName("Home").Build();
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, Language.EntityType, "en", "Language"));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteContentCommand(id, "en"), _cancellationToken));

    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
