using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateContentTypeCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeManager> _contentTypeManager = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly UpdateContentTypeCommandHandler _handler;

  public UpdateContentTypeCommandHandlerTests()
  {
    _handler = new UpdateContentTypeCommandHandler(
      _applicationContext.Object,
      _contentTypeManager.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentTypeManager.Setup(x => x.SaveAsync(It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the content type is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateContentTypeCommand(id, new UpdateContentTypePayload()), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentTypeManager.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update the content type and return the DTO.")]
  public async Task Given_ContentType_When_HandleAsync_Then_Updated()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);

    UpdateContentTypePayload payload = new()
    {
      IsInvariant = true,
      UniqueName = "Article",
      DisplayName = new Optional<string>("Article"),
      Description = new Optional<string>("A blog article.")
    };
    ContentTypeDto dto = new() { Id = id, UniqueName = "Article", IsInvariant = true };
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    ContentTypeDto result = await _handler.HandleAsync(new UpdateContentTypeCommand(id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(contentType.IsInvariant);
    Assert.Equal("Article", contentType.UniqueName.Value);
    Assert.Equal("Article", contentType.DisplayName?.Value);
    Assert.Equal("A blog article.", contentType.Description?.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, contentType, _cancellationToken), Times.Once);
    _contentTypeManager.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should update IsInvariant to false.")]
  public async Task Given_Invariant_When_HandleAsync_Then_IsInvariantFalse()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").WithIsInvariant().Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(new ContentTypeDto { Id = id });

    await _handler.HandleAsync(new UpdateContentTypeCommand(id, new UpdateContentTypePayload { IsInvariant = false }), _cancellationToken);

    Assert.False(contentType.IsInvariant);
    Assert.Equal("Page", contentType.UniqueName.Value);
  }

  [Fact(DisplayName = "It should not change anything when the payload is empty.")]
  public async Task Given_EmptyPayload_When_HandleAsync_Then_NoChanges()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").WithIsInvariant().WithDisplayName("Page").Build();
    contentType.ClearChanges();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(new ContentTypeDto { Id = id });

    await _handler.HandleAsync(new UpdateContentTypeCommand(id, new UpdateContentTypePayload()), _cancellationToken);

    Assert.True(contentType.IsInvariant);
    Assert.Equal("Page", contentType.UniqueName.Value);
    Assert.Equal("Page", contentType.DisplayName?.Value);
    Assert.Empty(contentType.Changes);
  }

  [Fact(DisplayName = "It should clear the display name and description with null values.")]
  public async Task Given_NullOptionals_When_HandleAsync_Then_Cleared()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").WithDisplayName("Page").WithDescription("Desc").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(new ContentTypeDto { Id = id });

    UpdateContentTypePayload payload = new()
    {
      DisplayName = new Optional<string>(null),
      Description = new Optional<string>(null)
    };
    await _handler.HandleAsync(new UpdateContentTypeCommand(id, payload), _cancellationToken);

    Assert.Null(contentType.DisplayName);
    Assert.Null(contentType.Description);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateContentTypePayload payload = new()
    {
      UniqueName = "invalid name with spaces!"
    };

    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new UpdateContentTypeCommand(_faker.Random.Guid(), payload), _cancellationToken));

    _contentTypeRepository.Verify(x => x.LoadAsync(It.IsAny<ContentTypeId>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
