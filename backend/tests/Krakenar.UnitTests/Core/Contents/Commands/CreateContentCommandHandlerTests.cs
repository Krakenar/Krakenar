using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateContentCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentManager> _contentManager = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<IContentTypeManager> _contentTypeManager = new();
  private readonly Mock<ILanguageManager> _languageManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CreateContentCommandHandler _handler;

  public CreateContentCommandHandlerTests()
  {
    _handler = new CreateContentCommandHandler(
      _applicationContext.Object,
      _contentManager.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _contentTypeManager.Object,
      _languageManager.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
    _contentRepository.Setup(x => x.LoadAsync(It.IsAny<ContentId>(), _cancellationToken)).ReturnsAsync((Content?)null);
  }

  [Fact(DisplayName = "It should create invariant content when the content type is invariant.")]
  public async Task Given_InvariantContentType_When_HandleAsync_Then_Created()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    CreateContentPayload payload = new("Settings", "SiteSettings")
    {
      DisplayName = "Site Settings",
      Description = "Global settings."
    };
    ContentDto dto = new() { Id = _faker.Random.Guid() };
    _contentTypeManager.Setup(x => x.FindAsync("Settings", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(dto);

    Content? saved = null;
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken))
      .Callback<Content, ContentType?, CancellationToken>((content, _, _) => saved = content)
      .Returns(Task.CompletedTask);

    ContentDto result = await _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.NotNull(saved);
    Assert.Equal("SiteSettings", saved.Invariant.UniqueName.Value);
    Assert.Equal("Site Settings", saved.Invariant.DisplayName?.Value);
    Assert.Equal("Global settings.", saved.Invariant.Description?.Value);
    Assert.Empty(saved.Locales);
    Assert.Equal(contentType.Id, saved.ContentTypeId);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateContent, _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(saved, It.IsAny<ContentType>(), _cancellationToken), Times.Once);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should create localized content when a language is provided.")]
  public async Task Given_Language_When_HandleAsync_Then_CreatedWithLocale()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    CreateContentPayload payload = new("Page", "Home") { Language = "en" };
    ContentDto dto = new() { Id = _faker.Random.Guid() };
    Content? saved = null;
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("en", nameof(payload.Language), _cancellationToken)).ReturnsAsync(language);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken))
      .Callback<Content, ContentType?, CancellationToken>((content, _, _) => saved = content)
      .Returns(Task.CompletedTask);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.NotNull(saved);
    Assert.True(saved.HasLocale(language.Id));
    Assert.Contains(saved.Changes, change => change is ContentCreated);
    Assert.Contains(saved.Changes, change => change is ContentLocaleChanged localeChanged && Equals(localeChanged.LanguageId, language.Id));
  }

  [Fact(DisplayName = "It should create content with the provided ID when it does not exist.")]
  public async Task Given_UnknownId_When_HandleAsync_Then_CreatedWithId()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    CreateContentPayload payload = new("Page", "Home") { Id = id };
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(new ContentDto { Id = id });

    ContentDto result = await _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken);

    Assert.Equal(id, result.Id);
    _contentRepository.Verify(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(It.Is<Content>(c => c.EntityId == id), It.IsAny<ContentType>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ContentIdAlreadyUsedException when the ID is already used.")]
  public async Task Given_ExistingId_When_HandleAsync_Then_ContentIdAlreadyUsedException()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    Content existing = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Existing").Build();
    CreateContentPayload payload = new("Page", "Home") { Id = id };
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(existing);

    var exception = await Assert.ThrowsAsync<ContentIdAlreadyUsedException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    Assert.Equal(id, exception.Data["ContentId"]);
    Assert.Equal(nameof(payload.Id), exception.Data["PropertyName"]);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should treat a blank language as missing.")]
  public async Task Given_BlankLanguageOnInvariant_When_HandleAsync_Then_Created()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    CreateContentPayload payload = new("Settings", "Home") { Language = "   " };
    ContentDto dto = new() { Id = _faker.Random.Guid() };
    _contentTypeManager.Setup(x => x.FindAsync("Settings", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken);

    Assert.Same(dto, result);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentManager.Verify(x => x.SaveAsync(It.Is<Content>(c => c.Locales.Count == 0), It.IsAny<ContentType>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw IncompatibleContentLocaleException when language is missing for a non-invariant content type.")]
  public async Task Given_MissingLanguage_When_HandleAsync_Then_IncompatibleContentLocaleException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    CreateContentPayload payload = new("Page", "Home");
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);

    var exception = await Assert.ThrowsAsync<IncompatibleContentLocaleException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(nameof(payload.Language), exception.Data["PropertyName"]);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw IncompatibleContentLocaleException when language is provided for an invariant content type.")]
  public async Task Given_LanguageOnInvariant_When_HandleAsync_Then_IncompatibleContentLocaleException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    CreateContentPayload payload = new("Settings", "Home") { Language = "en" };
    _contentTypeManager.Setup(x => x.FindAsync("Settings", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);

    var exception = await Assert.ThrowsAsync<IncompatibleContentLocaleException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    Assert.Equal("en", exception.Data["Language"]);
    Assert.Equal(nameof(payload.Language), exception.Data["PropertyName"]);
    _languageManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the content type is not found.")]
  public async Task Given_MissingContentType_When_HandleAsync_Then_EntityNotFoundException()
  {
    CreateContentPayload payload = new("Missing", "Home");
    _contentTypeManager.Setup(x => x.FindAsync("Missing", nameof(payload.ContentType), _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, ContentType.EntityType, "Missing", nameof(payload.ContentType)));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_MissingLanguage_When_HandleAsync_Then_EntityNotFoundException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    CreateContentPayload payload = new("Page", "Home") { Language = "en" };
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("en", nameof(payload.Language), _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, Language.EntityType, "en", nameof(payload.Language)));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateContentPayload payload = new(" ", " ");

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(payload.ContentType));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(payload.UniqueName));
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
