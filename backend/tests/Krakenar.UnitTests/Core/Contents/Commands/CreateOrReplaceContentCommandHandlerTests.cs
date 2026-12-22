using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceContentCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentManager> _contentManager = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<IContentTypeManager> _contentTypeManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CreateOrReplaceContentCommandHandler _handler;

  public CreateOrReplaceContentCommandHandlerTests()
  {
    _handler = new CreateOrReplaceContentCommandHandler(
      _applicationContext.Object,
      _contentManager.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _contentTypeManager.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
    _contentRepository.Setup(x => x.LoadAsync(It.IsAny<ContentId>(), _cancellationToken)).ReturnsAsync((Content?)null);
  }

  [Fact(DisplayName = "It should create a new content when no ID is provided.")]
  public async Task Given_NoId_When_HandleAsync_Then_Created()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();
    CreateOrReplaceContentPayload payload = new("Settings", "SiteSettings")
    {
      DisplayName = "Site Settings",
      Description = "Global settings."
    };
    ContentDto dto = new() { Id = _faker.Random.Guid() };
    Content? saved = null;
    _contentTypeManager.Setup(x => x.FindAsync("Settings", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(dto);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken))
      .Callback<Content, ContentType?, CancellationToken>((content, _, _) => saved = content)
      .Returns(Task.CompletedTask);

    CreateOrReplaceContentResult result = await _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.Content);
    Assert.NotNull(saved);
    Assert.Equal("SiteSettings", saved.Invariant.UniqueName.Value);
    Assert.Equal("Site Settings", saved.Invariant.DisplayName?.Value);
    Assert.Equal("Global settings.", saved.Invariant.Description?.Value);
    Assert.Empty(saved.Locales);
    Assert.Equal(contentType.Id, saved.ContentTypeId);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateContent, _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.LoadAsync(It.IsAny<ContentId>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentManager.Verify(x => x.SaveAsync(saved, contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should create content with the provided ID when it does not exist.")]
  public async Task Given_UnknownId_When_HandleAsync_Then_CreatedWithId()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    CreateOrReplaceContentPayload payload = new("Page", "Home");
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(new ContentDto { Id = id });

    CreateOrReplaceContentResult result = await _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, id), _cancellationToken);

    Assert.True(result.Created);
    Assert.Equal(id, result.Content.Id);
    _contentRepository.Verify(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken), Times.Once);
    _contentManager.Verify(x => x.SaveAsync(It.Is<Content>(c => c.EntityId == id), contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace the invariant of an existing content.")]
  public async Task Given_ExistingContent_When_HandleAsync_Then_Replaced()
  {
    Guid id = _faker.Random.Guid();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithId(id).WithUniqueName("OldName").Build();
    content.ClearChanges();
    CreateOrReplaceContentPayload payload = new("Page", "NewName")
    {
      DisplayName = "New Name",
      Description = "Updated content."
    };
    ContentDto dto = new() { Id = id, Invariant = new ContentLocaleDto { UniqueName = "NewName" } };
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(content, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceContentResult result = await _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.Content);
    Assert.Equal("NewName", content.Invariant.UniqueName.Value);
    Assert.Equal("New Name", content.Invariant.DisplayName?.Value);
    Assert.Equal("Updated content.", content.Invariant.Description?.Value);
    Assert.Contains(content.Changes, change => change is ContentLocaleChanged localeChanged && localeChanged.LanguageId is null);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, content, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateContent, It.IsAny<CancellationToken>()), Times.Never);
    _contentManager.Verify(x => x.SaveAsync(content, contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should resolve invariant field values by field definition unique name.")]
  public async Task Given_FieldValues_When_HandleAsync_Then_ResolvedOnInvariant()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").WithIsInvariant().Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      FieldValues = { [field.UniqueName.Value] = " Hello " }
    };
    Content? saved = null;
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(new ContentDto());
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken))
      .Callback<Content, ContentType?, CancellationToken>((content, _, _) => saved = content)
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, Id: null), _cancellationToken);

    Assert.NotNull(saved);
    KeyValuePair<Guid, FieldValue> fieldValue = Assert.Single(saved.Invariant.FieldValues);
    Assert.Equal(field.Id, fieldValue.Key);
    Assert.Equal("Hello", fieldValue.Value.Value);
  }

  [Fact(DisplayName = "It should throw ContentTypeCannotBeChangedException when replacing with another content type.")]
  public async Task Given_DifferentContentType_When_HandleAsync_Then_ContentTypeCannotBeChangedException()
  {
    Guid id = _faker.Random.Guid();
    ContentType originalType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    ContentType otherType = new ContentTypeBuilder().WithUniqueName("Article").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(originalType).WithId(id).WithUniqueName("Home").Build();
    CreateOrReplaceContentPayload payload = new("Article", "Home");
    _contentRepository.Setup(x => x.LoadAsync(new ContentId(realmId: null, id), _cancellationToken)).ReturnsAsync(content);
    _contentTypeManager.Setup(x => x.FindAsync("Article", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(otherType);

    ContentTypeCannotBeChangedException exception = await Assert.ThrowsAsync<ContentTypeCannotBeChangedException>(
      () => _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, id), _cancellationToken));

    Assert.Equal(id, exception.Data["ContentId"]);
    Assert.Equal(originalType.EntityId, exception.Data["ExpectedContentTypeId"]);
    Assert.Equal(otherType.EntityId, exception.Data["AttemptedContentTypeId"]);
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the content type is not found.")]
  public async Task Given_MissingContentType_When_HandleAsync_Then_EntityNotFoundException()
  {
    CreateOrReplaceContentPayload payload = new("Missing", "Home");
    _contentTypeManager.Setup(x => x.FindAsync("Missing", nameof(payload.ContentType), _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, ContentType.EntityType, "Missing", nameof(payload.ContentType)));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, Id: null), _cancellationToken));

    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when a field is undefined.")]
  public async Task Given_UndefinedField_When_HandleAsync_Then_ValidationException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    CreateOrReplaceContentPayload payload = new("Page", "Home")
    {
      FieldValues = { ["Missing"] = "value" }
    };
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);

    FluentValidation.ValidationException exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, error => error is UndefinedFieldFailure && error.ErrorCode == "FieldDefinitionValidator");
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceContentPayload payload = new(" ", " ");

    FluentValidation.ValidationException exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceContentCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(payload.ContentType));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(payload.UniqueName));
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentTypeManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
