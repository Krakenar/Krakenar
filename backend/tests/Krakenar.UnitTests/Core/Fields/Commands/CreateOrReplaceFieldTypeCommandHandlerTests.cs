using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceFieldTypeCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 17, 14, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IFieldManager> _fieldManager = new();
  private readonly Mock<IFieldTypeQuerier> _fieldTypeQuerier = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CreateOrReplaceFieldTypeCommandHandler _handler;

  public CreateOrReplaceFieldTypeCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CreateOrReplaceFieldTypeCommandHandler(
      _applicationContext.Object,
      _contentTypeQuerier.Object,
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

  [Fact(DisplayName = "HandleAsync: it should create a related-content field type when the content type exists.")]
  public async Task Given_ExistingContentType_When_CreateRelatedContent_Then_Created()
  {
    Guid contentTypeId = Guid.NewGuid();
    CreateOrReplaceFieldTypePayload payload = new("Author")
    {
      RelatedContent = new RelatedContentSettingsDto(contentTypeId, isMultiple: true)
    };
    FieldTypeDto dto = new() { UniqueName = "Author" };
    _contentTypeQuerier.Setup(x => x.ExistsAsync(contentTypeId, _cancellationToken)).ReturnsAsync(true);
    _fieldTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<FieldType>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceFieldTypeResult result = await _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.FieldType);
    _contentTypeQuerier.Verify(x => x.ExistsAsync(contentTypeId, _cancellationToken), Times.Once);
    _fieldManager.Verify(x => x.SaveAsync(It.Is<FieldType>(f =>
      f.DataType == DataType.RelatedContent
      && f.Settings.Equals(new RelatedContentSettings(contentTypeId, isMultiple: true))), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should replace a related-content field type when the content type exists.")]
  public async Task Given_ExistingContentType_When_ReplaceRelatedContent_Then_Replaced()
  {
    Guid id = Guid.NewGuid();
    Guid contentTypeId = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    FieldType existing = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Author"), new RelatedContentSettings(Guid.NewGuid()));
    CreateOrReplaceFieldTypePayload payload = new("Writer")
    {
      RelatedContent = new RelatedContentSettingsDto(contentTypeId, isMultiple: false)
    };
    FieldTypeDto dto = new() { Id = id, UniqueName = "Writer" };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(existing);
    _contentTypeQuerier.Setup(x => x.ExistsAsync(contentTypeId, _cancellationToken)).ReturnsAsync(true);
    _fieldTypeQuerier.Setup(x => x.ReadAsync(existing, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceFieldTypeResult result = await _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Equal("Writer", existing.UniqueName.Value);
    Assert.Equal(new RelatedContentSettings(contentTypeId), existing.Settings);
    _contentTypeQuerier.Verify(x => x.ExistsAsync(contentTypeId, _cancellationToken), Times.Once);
    _fieldManager.Verify(x => x.SaveAsync(existing, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when creating a related-content field type for a missing content type.")]
  public async Task Given_MissingContentType_When_CreateRelatedContent_Then_EntityNotFoundException()
  {
    Guid contentTypeId = Guid.NewGuid();
    CreateOrReplaceFieldTypePayload payload = new("Author")
    {
      RelatedContent = new RelatedContentSettingsDto(contentTypeId)
    };
    _contentTypeQuerier.Setup(x => x.ExistsAsync(contentTypeId, _cancellationToken)).ReturnsAsync(false);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, Id: null), _cancellationToken));

    Assert.Equal(ContentType.EntityType, exception.Data["EntityType"]);
    Assert.Equal(contentTypeId.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("RelatedContent.ContentTypeId", exception.Data["PropertyName"]);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateFieldType, It.IsAny<CancellationToken>()), Times.Never);
    _fieldManager.Verify(x => x.SaveAsync(It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when replacing a related-content field type for a missing content type.")]
  public async Task Given_MissingContentType_When_ReplaceRelatedContent_Then_EntityNotFoundException()
  {
    Guid id = Guid.NewGuid();
    Guid contentTypeId = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, id);
    FieldType existing = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Author"), new RelatedContentSettings(Guid.NewGuid()));
    CreateOrReplaceFieldTypePayload payload = new("Writer")
    {
      RelatedContent = new RelatedContentSettingsDto(contentTypeId)
    };

    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(existing);
    _contentTypeQuerier.Setup(x => x.ExistsAsync(contentTypeId, _cancellationToken)).ReturnsAsync(false);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, id), _cancellationToken));

    Assert.Equal(contentTypeId.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Author", existing.UniqueName.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
    _fieldManager.Verify(x => x.SaveAsync(It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should not query content types when related-content settings are omitted.")]
  public async Task Given_NoRelatedContent_When_HandleAsync_Then_ContentTypeNotQueried()
  {
    CreateOrReplaceFieldTypePayload payload = new("Skills") { Boolean = new BooleanSettingsDto() };
    FieldTypeDto dto = new() { UniqueName = "Skills" };
    _fieldTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<FieldType>(), _cancellationToken)).ReturnsAsync(dto);

    await _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, Id: null), _cancellationToken);

    _contentTypeQuerier.Verify(x => x.ExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the related content type identifier is empty.")]
  public async Task Given_EmptyContentTypeId_When_CreateRelatedContent_Then_EntityNotFoundException()
  {
    CreateOrReplaceFieldTypePayload payload = new("Author")
    {
      RelatedContent = new RelatedContentSettingsDto(Guid.Empty)
    };
    _contentTypeQuerier.Setup(x => x.ExistsAsync(Guid.Empty, _cancellationToken)).ReturnsAsync(false);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateOrReplaceFieldTypeCommand(payload, Id: null), _cancellationToken));

    Assert.Equal(Guid.Empty.ToString(), exception.Data["AttemptedValue"]);
    _contentTypeQuerier.Verify(x => x.ExistsAsync(Guid.Empty, _cancellationToken), Times.Once);
  }
}
