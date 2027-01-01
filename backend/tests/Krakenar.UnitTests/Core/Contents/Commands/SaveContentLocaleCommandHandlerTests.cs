using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SaveContentLocaleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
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
    _cancellationToken = default;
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

  [Fact(DisplayName = "It should save a language locale.")]
  public async Task Given_Language_When_HandleAsync_Then_LocaleSaved()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("fr"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Accueil")
    {
      DisplayName = "Accueil",
      Description = "Page d'accueil."
    };
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("fr", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new SaveContentLocaleCommand(id, "fr", payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("Home", content.Invariant.UniqueName.Value);
    Assert.True(content.HasLocale(language.Id));
    Assert.Equal("Accueil", content.FindLocale(language.Id).UniqueName.Value);
    Assert.Equal("Accueil", content.FindLocale(language.Id).DisplayName?.Value);
    Assert.Equal("Page d'accueil.", content.FindLocale(language.Id).Description?.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, content, _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(content, It.IsAny<ContentType>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should update an existing language locale.")]
  public async Task Given_ExistingLocale_When_HandleAsync_Then_LocaleUpdated()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    content.SetLocale(language, new ContentLocale(new UniqueName(new UniqueNameSettings(), "Old")));
    content.ClearChanges();
    SaveContentLocalePayload payload = new("Home");
    ContentDto dto = new() { Id = id };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    ContentDto result = await _handler.HandleAsync(new SaveContentLocaleCommand(id, "en", payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("Home", content.FindLocale(language.Id).UniqueName.Value);
    Assert.Equal("Home", content.Invariant.UniqueName.Value);
    _contentManager.Verify(x => x.SaveAsync(content, It.IsAny<ContentType>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should resolve locale field values by field definition unique name.")]
  public async Task Given_FieldValues_When_HandleAsync_Then_ResolvedOnLocale()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    contentType.SetField(field);
    contentType.ClearChanges();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Hello").Build();
    SaveContentLocalePayload payload = new("Hello")
    {
      FieldValues = { [field.UniqueName.Value] = " Hello world. " }
    };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(new ContentDto { Id = id });

    await _handler.HandleAsync(new SaveContentLocaleCommand(id, "en", payload), _cancellationToken);

    KeyValuePair<Guid, FieldValue> fieldValue = Assert.Single(content.FindLocale(language.Id).FieldValues);
    Assert.Equal(field.Id, fieldValue.Key);
    Assert.Equal("Hello world.", fieldValue.Value.Value);
    Assert.Empty(content.Invariant.FieldValues);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the content is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();
    SaveContentLocalePayload payload = new("Home");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, "en", payload), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw IncompatibleContentLocaleException when the content type is invariant.")]
  public async Task Given_InvariantContentType_When_HandleAsync_Then_IncompatibleContentLocaleException()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Home");
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);

    IncompatibleContentLocaleException exception = await Assert.ThrowsAsync<IncompatibleContentLocaleException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, "en", payload), _cancellationToken));

    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal("en", exception.Data["Language"]);
    Assert.Equal("Language", exception.Data["PropertyName"]);
    Assert.Equal("Home", content.Invariant.UniqueName.Value);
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
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, "en", payload), _cancellationToken));

    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should look up a blank language instead of updating the invariant.")]
  public async Task Given_BlankLanguage_When_HandleAsync_Then_LanguageLookedUp()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Homepage");
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("   ", "Language", _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, Language.EntityType, "   ", "Language"));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, "   ", payload), _cancellationToken));

    Assert.Equal("Home", content.Invariant.UniqueName.Value);
    Assert.Empty(content.Locales);
    _languageManager.Verify(x => x.FindAsync("   ", "Language", _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SaveContentLocalePayload payload = new(" ");

    FluentValidation.ValidationException exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(_faker.Random.Guid(), "en", payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(payload.UniqueName));
    _contentRepository.Verify(x => x.LoadAsync(It.IsAny<ContentId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when a field is undefined.")]
  public async Task Given_UndefinedField_When_HandleAsync_Then_ValidationException()
  {
    Guid id = _faker.Random.Guid();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("Home").Build();
    SaveContentLocalePayload payload = new("Home")
    {
      FieldValues = { ["Missing"] = "value" }
    };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeRepository.Setup(x => x.LoadAsync(content.ContentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("en", "Language", _cancellationToken)).ReturnsAsync(language);

    FluentValidation.ValidationException exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, "en", payload), _cancellationToken));

    Assert.Contains(exception.Errors, error => error is UndefinedFieldFailure && error.ErrorCode == "FieldDefinitionValidator");
    Assert.Empty(content.Locales);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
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
      () => _handler.HandleAsync(new SaveContentLocaleCommand(id, "en", payload), _cancellationToken));
  }
}
