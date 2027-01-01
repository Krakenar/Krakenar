using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteContentTypeCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly DeleteContentTypeCommandHandler _handler;

  public DeleteContentTypeCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteContentTypeCommandHandler(
      _applicationContext.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _permissionService.Object);

    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);
  }

  [Fact(DisplayName = "HandleAsync: it should delete the content type and return the DTO.")]
  public async Task Given_ContentType_When_HandleAsync_Then_Deleted()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").WithIsInvariant().Build();
    ContentTypeDto dto = new() { Id = id, UniqueName = "Page", IsInvariant = true };

    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    ContentTypeDto result = await _handler.HandleAsync(new DeleteContentTypeCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(result.IsInvariant);
    Assert.True(contentType.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, contentType, _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the content type is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteContentTypeCommand(id), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
