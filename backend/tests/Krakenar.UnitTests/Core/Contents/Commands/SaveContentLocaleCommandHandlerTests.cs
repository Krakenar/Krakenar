using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SaveContentLocaleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentManager> _contentManager = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<ILanguageManager> _languageManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly SaveContentLocaleCommandHandler _handler;

  public SaveContentLocaleCommandHandlerTests()
  {
    _handler = new SaveContentLocaleCommandHandler(
      _applicationContext.Object,
      _contentManager.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _contentTypeRepository.Object,
      _languageManager.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
    _contentRepository.Setup(x => x.LoadAsync(It.IsAny<ContentId>(), _cancellationToken)).ReturnsAsync((Content?)null);
  }

  [Fact(DisplayName = "It should update the invariant when language is omitted.")]
  public async Task Given_NoLanguage_When_HandleAsync_Then_InvariantUpdated()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Old").Build();
    SaveContentLocalePayload payload = new("SiteSettings")
    {
      DisplayName = "Site Settings",
      Description = "Updated."
    };
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, Language: null), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("SiteSettings", content.Invariant.UniqueName.Value);
    Assert.Equal("Site Settings", content.Invariant.DisplayName?.Value);
    Assert.Equal("Updated.", content.Invariant.Description?.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, content, _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(content, It.IsAny<ContentType>(), _cancellationToken), Times.Once);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update a language locale when language is provided.")]
  public async Task Given_Language_When_HandleAsync_Then_LocaleUpdated()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("fr"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Accueil") { DisplayName = "Accueil" };
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("fr", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, "fr"), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(content.HasLocale(language.Id));
    Assert.Equal("Accueil", content.FindLocale(language.Id).UniqueName.Value);
    _contentManager.Verify(x => x.SaveAsync(content, It.IsAny<ContentType>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the content is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    SaveContentLocalePayload payload = new("Home");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, Language: null), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update the invariant of a variant content type when language is omitted.")]
  public async Task Given_VariantWithoutLanguage_When_HandleAsync_Then_InvariantUpdated()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Homepage");
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, Language: null), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("Homepage", content.Invariant.UniqueName.Value);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentManager.Verify(x => x.SaveAsync(content, It.IsAny<ContentType>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should treat a blank language as omitted.")]
  public async Task Given_BlankLanguage_When_HandleAsync_Then_InvariantUpdated()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Old").Build();
    SaveContentLocalePayload payload = new("New");
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, "   "), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("New", content.Invariant.UniqueName.Value);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw IncompatibleContentLocaleException when language is provided for an invariant content type.")]
  public async Task Given_LanguageOnInvariant_When_HandleAsync_Then_IncompatibleContentLocaleException()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Home");
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);

    var exception = await Assert.ThrowsAsync<IncompatibleContentLocaleException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, "en"), _cancellationToken));

    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal("en", exception.Data["Language"]);
    Assert.Equal("Language", exception.Data["PropertyName"]);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_MissingLanguage_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Home");
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, Language.EntityType, "en", "Language"));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, "en"), _cancellationToken));

    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SaveContentLocalePayload payload = new(" ");

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(_faker.Random.Guid(), payload, Language: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(payload.UniqueName));
    _contentRepository.Verify(x => x.LoadAsync(It.IsAny<ContentId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw InvalidOperationException when the content type cannot be loaded.")]
  public async Task Given_MissingContentType_When_HandleAsync_Then_InvalidOperationException()
  {
    Guid id = _faker.Random.Guid();
    Content content = new ContentBuilder().WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Home");
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync((ContentType?)null);

    await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, payload, Language: null), _cancellationToken));
  }
}
