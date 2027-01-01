using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteFieldDefinitionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 18, 15, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly DeleteFieldDefinitionCommandHandler _handler;

  public DeleteFieldDefinitionCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteFieldDefinitionCommandHandler(
      _applicationContext.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((Core.Realms.RealmId?)null);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should delete an existing field definition.")]
  public async Task Given_ExistingField_When_HandleAsync_Then_Deleted()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    ContentTypeDto dto = new() { Id = contentType.EntityId };
    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    ContentTypeDto result = await _handler.HandleAsync(
      new DeleteFieldDefinitionCommand(contentType.EntityId, field.Id),
      _cancellationToken);

    Assert.Same(dto, result);
    Assert.Empty(contentType.Fields);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, contentType, _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when content type is missing.")]
  public async Task Given_MissingContentType_When_HandleAsync_Then_EntityNotFoundException()
  {
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteFieldDefinitionCommand(Guid.NewGuid(), Guid.NewGuid()), _cancellationToken));
  }

  [Fact(DisplayName = "HandleAsync: it should throw FieldDefinitionNotFoundException when field definition is missing.")]
  public async Task Given_MissingField_When_HandleAsync_Then_FieldDefinitionNotFoundException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    Guid missingFieldId = Guid.NewGuid();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);

    FieldDefinitionNotFoundException exception = await Assert.ThrowsAsync<FieldDefinitionNotFoundException>(
      () => _handler.HandleAsync(new DeleteFieldDefinitionCommand(contentType.EntityId, missingFieldId), _cancellationToken));

    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(missingFieldId.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("FieldId", exception.Data["PropertyName"]);
    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
