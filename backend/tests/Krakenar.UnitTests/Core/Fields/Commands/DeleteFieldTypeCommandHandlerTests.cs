using Krakenar.Contracts.Fields;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteFieldTypeCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 17, 14, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IFieldTypeQuerier> _fieldTypeQuerier = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly DeleteFieldTypeCommandHandler _handler;

  public DeleteFieldTypeCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteFieldTypeCommandHandler(
      _applicationContext.Object,
      _fieldTypeQuerier.Object,
      _fieldTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, It.IsAny<FieldType>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should delete the field type and return the DTO.")]
  public async Task Given_FieldType_When_HandleAsync_Then_Deleted()
  {
    Guid id = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    FieldType fieldType = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Skills"), new BooleanSettings());
    FieldTypeDto dto = new() { Id = id, UniqueName = "Skills" };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(fieldType);
    _fieldTypeQuerier.Setup(x => x.ReadAsync(fieldType, _cancellationToken)).ReturnsAsync(dto);

    FieldTypeDto result = await _handler.HandleAsync(new DeleteFieldTypeCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(fieldType.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, fieldType, _cancellationToken), Times.Once);
    _fieldTypeRepository.Verify(x => x.SaveAsync(fieldType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when field type is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _fieldTypeRepository.Setup(x => x.LoadAsync(It.IsAny<FieldTypeId>(), _cancellationToken)).ReturnsAsync((FieldType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteFieldTypeCommand(Guid.NewGuid()), _cancellationToken));

    _fieldTypeRepository.Verify(x => x.SaveAsync(It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
