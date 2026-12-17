using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateFieldTypeCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly DateTime _now = new(2026, 12, 17, 14, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IFieldManager> _fieldManager = new();
  private readonly Mock<IFieldTypeQuerier> _fieldTypeQuerier = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly UpdateFieldTypeCommandHandler _handler;

  public UpdateFieldTypeCommandHandlerTests()
  {
    _handler = new UpdateFieldTypeCommandHandler(
      _applicationContext.Object,
      _fieldManager.Object,
      _fieldTypeQuerier.Object,
      _fieldTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<FieldType>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should update the field type and return the DTO.")]
  public async Task Given_ValidPayload_When_HandleAsync_Then_Updated()
  {
    Guid id = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    FieldType fieldType = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Skills"), new NumberSettings(0, 10, null));
    NumberSettings nextSettings = new(1, 20, 0.5);
    UpdateFieldTypePayload payload = new()
    {
      UniqueName = "SkillScore",
      DisplayName = new Optional<string>("Skill Score"),
      Number = new NumberSettingsDto(1, 20, 0.5)
    };
    FieldTypeDto dto = new() { Id = id, UniqueName = "SkillScore" };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(fieldType);
    _fieldTypeQuerier.Setup(x => x.ReadAsync(fieldType, _cancellationToken)).ReturnsAsync(dto);

    FieldTypeDto result = await _handler.HandleAsync(new UpdateFieldTypeCommand(id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("SkillScore", fieldType.UniqueName.Value);
    Assert.Equal("Skill Score", fieldType.DisplayName?.Value);
    Assert.Equal(nextSettings, fieldType.Settings);
    _fieldManager.Verify(x => x.SaveAsync(fieldType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should succeed for an empty payload without changing settings.")]
  public async Task Given_EmptyPayload_When_HandleAsync_Then_SavedUnchangedSettings()
  {
    Guid id = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    NumberSettings settings = new(0, 10, 1);
    FieldType fieldType = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Skills"), settings);
    FieldTypeDto dto = new() { Id = id };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(fieldType);
    _fieldTypeQuerier.Setup(x => x.ReadAsync(fieldType, _cancellationToken)).ReturnsAsync(dto);

    FieldTypeDto result = await _handler.HandleAsync(new UpdateFieldTypeCommand(id, new UpdateFieldTypePayload()), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal(settings, fieldType.Settings);
    _fieldManager.Verify(x => x.SaveAsync(fieldType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when field type is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _fieldTypeRepository.Setup(x => x.LoadAsync(It.IsAny<FieldTypeId>(), _cancellationToken)).ReturnsAsync((FieldType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateFieldTypeCommand(Guid.NewGuid(), new UpdateFieldTypePayload()), _cancellationToken));
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload fields are invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateFieldTypePayload payload = new() { UniqueName = new string('a', UniqueName.MaximumLength + 1) };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateFieldTypeCommand(Guid.NewGuid(), payload), _cancellationToken));

    _fieldTypeRepository.Verify(x => x.LoadAsync(It.IsAny<FieldTypeId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload settings mismatch the field type.")]
  public async Task Given_MismatchedSettings_When_HandleAsync_Then_ValidationException()
  {
    Guid id = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    FieldType fieldType = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Skills"), new BooleanSettings());
    UpdateFieldTypePayload payload = new() { Tags = new TagsSettingsDto() };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(fieldType);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateFieldTypeCommand(id, payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UpdateFieldTypePayload.Tags) && e.ErrorCode == "NullValidator");
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
    _fieldManager.Verify(x => x.SaveAsync(It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
