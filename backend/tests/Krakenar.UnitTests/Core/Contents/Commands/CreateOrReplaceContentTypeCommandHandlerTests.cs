using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceContentTypeCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeManager> _contentTypeManager = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CreateOrReplaceContentTypeCommandHandler _handler;

  public CreateOrReplaceContentTypeCommandHandlerTests()
  {
    _handler = new CreateOrReplaceContentTypeCommandHandler(
      _applicationContext.Object,
      _contentTypeManager.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentTypeManager.Setup(x => x.SaveAsync(It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);
  }

  [Fact(DisplayName = "It should create a new content type when no ID is provided.")]
  public async Task Given_NoId_When_HandleAsync_Then_Created()
  {
    CreateOrReplaceContentTypePayload payload = new("BlogArticle")
    {
      DisplayName = "Blog Article",
      Description = "A blog article."
    };
    ContentTypeDto dto = new() { UniqueName = "BlogArticle" };
    _contentTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<ContentType>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceContentTypeResult result = await _handler.HandleAsync(new CreateOrReplaceContentTypeCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.ContentType);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateContentType, _cancellationToken), Times.Once);
    _contentTypeManager.Verify(x => x.SaveAsync(
      It.Is<ContentType>(c => c.UniqueName.Value == "BlogArticle"
        && !c.IsInvariant
        && c.DisplayName!.Value == "Blog Article"
        && c.Description!.Value == "A blog article."),
      _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should create an invariant content type when IsInvariant is true.")]
  public async Task Given_IsInvariant_When_HandleAsync_Then_CreatedInvariant()
  {
    CreateOrReplaceContentTypePayload payload = new("Settings", isInvariant: true);
    ContentTypeDto dto = new() { UniqueName = "Settings", IsInvariant = true };
    _contentTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<ContentType>(), _cancellationToken)).ReturnsAsync(dto);
    ContentType? saved = null;
    _contentTypeManager.Setup(x => x.SaveAsync(It.IsAny<ContentType>(), _cancellationToken))
      .Callback<ContentType, CancellationToken>((contentType, _) => saved = contentType)
      .Returns(Task.CompletedTask);

    CreateOrReplaceContentTypeResult result = await _handler.HandleAsync(new CreateOrReplaceContentTypeCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.True(result.ContentType.IsInvariant);
    Assert.NotNull(saved);
    Assert.True(saved.IsInvariant);
    ContentTypeCreated created = Assert.IsType<ContentTypeCreated>(saved.Changes.First());
    Assert.True(created.IsInvariant);
    Assert.DoesNotContain(saved.Changes, change => change is ContentTypeUpdated updated && updated.IsInvariant.HasValue);
  }

  [Fact(DisplayName = "It should create a content type with the provided ID when it does not exist.")]
  public async Task Given_UnknownId_When_HandleAsync_Then_CreatedWithId()
  {
    Guid id = _faker.Random.Guid();
    CreateOrReplaceContentTypePayload payload = new("Page");
    _contentTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<ContentType>(), _cancellationToken)).ReturnsAsync(new ContentTypeDto { Id = id });

    CreateOrReplaceContentTypeResult result = await _handler.HandleAsync(new CreateOrReplaceContentTypeCommand(payload, id), _cancellationToken);

    Assert.True(result.Created);
    _contentTypeRepository.Verify(x => x.LoadAsync(new ContentTypeId(realmId: null, id), _cancellationToken), Times.Once);
    _contentTypeManager.Verify(x => x.SaveAsync(It.Is<ContentType>(c => c.EntityId == id), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace an existing content type when found by ID.")]
  public async Task Given_ExistingContentType_When_HandleAsync_Then_Replaced()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("OldName").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);

    CreateOrReplaceContentTypePayload payload = new("NewName")
    {
      DisplayName = "New Name"
    };
    ContentTypeDto dto = new() { Id = id, UniqueName = "NewName" };
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceContentTypeResult result = await _handler.HandleAsync(new CreateOrReplaceContentTypeCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.ContentType);
    Assert.Equal("NewName", contentType.UniqueName.Value);
    Assert.Equal("New Name", contentType.DisplayName?.Value);
    Assert.False(contentType.IsInvariant);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, contentType, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateContentType, It.IsAny<CancellationToken>()), Times.Never);
    _contentTypeManager.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace IsInvariant on an existing content type.")]
  public async Task Given_ExistingContentType_When_ReplaceIsInvariant_Then_IsInvariantUpdated()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(new ContentTypeDto { Id = id, IsInvariant = true });

    CreateOrReplaceContentTypePayload payload = new("Page", isInvariant: true);

    CreateOrReplaceContentTypeResult result = await _handler.HandleAsync(new CreateOrReplaceContentTypeCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.True(contentType.IsInvariant);
    Assert.Contains(contentType.Changes, change => change is ContentTypeUpdated updated && updated.IsInvariant == true);
    _contentTypeManager.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should switch an invariant content type back to variant when replaced with IsInvariant false.")]
  public async Task Given_InvariantContentType_When_ReplaceWithFalse_Then_Variant()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").WithIsInvariant().Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(new ContentTypeDto { Id = id });

    await _handler.HandleAsync(new CreateOrReplaceContentTypeCommand(new CreateOrReplaceContentTypePayload("Page", isInvariant: false), id), _cancellationToken);

    Assert.False(contentType.IsInvariant);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceContentTypePayload payload = new(string.Empty);

    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceContentTypeCommand(payload, Id: null), _cancellationToken));

    _contentTypeManager.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
