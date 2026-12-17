using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceFieldTypeCommandHandlerTests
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

  private readonly CreateOrReplaceFieldTypeCommandHandler _handler;

  public CreateOrReplaceFieldTypeCommandHandlerTests()
  {
    _handler = new CreateOrReplaceFieldTypeCommandHandler(
      _applicationContext.Object,
      _fieldManager.Object,
      _fieldTypeQuerier.Object,
      _fieldTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateFieldType, _cancellationToken)).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<FieldType>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should create a new field type when not found.")]
  public async Task Given_NewFieldType_When_HandleAsync_Then_Created()
  {
    CreateOrReplaceFieldTypePayload payload = new("Skills")
    {
      DisplayName = "Skill List",
      Description = "Selectable skills.",
      Boolean = new BooleanSettingsDto()
    };
    FieldTypeDto dto = new() { UniqueName = "Skills" };
    _fieldTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<FieldType>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceFieldTypeResult result = await _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.FieldType);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateFieldType, _cancellationToken), Times.Once);
    _fieldManager.Verify(x => x.SaveAsync(It.Is<FieldType>(f => f.UniqueName.Value == "Skills" && f.DataType == DataType.Boolean), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should replace an existing field type when found.")]
  public async Task Given_ExistingFieldType_When_HandleAsync_Then_Replaced()
  {
    Guid id = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    FieldType existing = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "OldName"), new StringSettings(1, 32, null));
    CreateOrReplaceFieldTypePayload payload = new("NewName")
    {
      String = new StringSettingsDto(2, 64, "^[a-z]+$")
    };
    StringSettings settings = new(2, 64, "^[a-z]+$");
    FieldTypeDto dto = new() { Id = id, UniqueName = "NewName" };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(existing);
    _fieldTypeQuerier.Setup(x => x.ReadAsync(existing, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceFieldTypeResult result = await _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.FieldType);
    Assert.Equal("NewName", existing.UniqueName.Value);
    Assert.Equal(settings, existing.Settings);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, existing, _cancellationToken), Times.Once);
    _fieldManager.Verify(x => x.SaveAsync(existing, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceFieldTypePayload payload = new("") { Boolean = new BooleanSettingsDto() };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, Id: null), _cancellationToken));

    _fieldTypeRepository.Verify(x => x.LoadAsync(It.IsAny<FieldTypeId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when replace payload settings mismatch the field type.")]
  public async Task Given_MismatchedSettingsOnReplace_When_HandleAsync_Then_ValidationException()
  {
    Guid id = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    FieldType existing = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Skills"), new BooleanSettings());
    CreateOrReplaceFieldTypePayload payload = new("Skills") { Tags = new TagsSettingsDto() };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(existing);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, id), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.Boolean) && e.ErrorCode == "NotNullValidator");
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(CreateOrReplaceFieldTypePayload.Tags) && e.ErrorCode == "NullValidator");
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
    _fieldManager.Verify(x => x.SaveAsync(It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
