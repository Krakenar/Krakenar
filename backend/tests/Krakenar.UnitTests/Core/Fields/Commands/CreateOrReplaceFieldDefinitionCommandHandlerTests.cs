using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceFieldDefinitionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 18, 15, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IFieldManager> _fieldManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CreateOrReplaceFieldDefinitionCommandHandler _handler;

  public CreateOrReplaceFieldDefinitionCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CreateOrReplaceFieldDefinitionCommandHandler(
      _applicationContext.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _fieldManager.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((Core.Realms.RealmId?)null);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should create a field definition on the content type.")]
  public async Task Given_NewField_When_HandleAsync_Then_Created()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldType fieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "String"), new StringSettings(1, 100, null));
    CreateOrReplaceFieldDefinitionPayload payload = new(fieldType.EntityId.ToString(), "Title")
    {
      DisplayName = " Title ",
      IsRequired = true
    };
    ContentTypeDto dto = new() { Id = contentType.EntityId, UniqueName = "Article" };

    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);
    _fieldManager.Setup(x => x.FindAsync(payload.FieldType, nameof(payload.FieldType), _cancellationToken)).ReturnsAsync(fieldType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    ContentTypeDto result = await _handler.HandleAsync(
      new CreateOrReplaceFieldDefinitionCommand(contentType.EntityId, payload, FieldId: null),
      _cancellationToken);

    Assert.Same(dto, result);
    FieldDefinition field = Assert.Single(contentType.Fields);
    Assert.Equal("Title", field.UniqueName.Value);
    Assert.Equal("Title", field.DisplayName?.Value);
    Assert.True(field.IsRequired);
    Assert.Equal(fieldType.Id, field.FieldTypeId);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, contentType, _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
    _fieldManager.Verify(x => x.FindAsync(payload.FieldType, nameof(payload.FieldType), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should replace an existing field definition when FieldType stays the same.")]
  public async Task Given_ExistingField_When_HandleAsync_Then_Replaced()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldType fieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "String"), new StringSettings(1, 100, null));
    FieldDefinition existing = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Title")
      .Build();
    contentType.SetField(existing);
    contentType.ClearChanges();

    CreateOrReplaceFieldDefinitionPayload payload = new(fieldType.EntityId.ToString(), "Headline")
    {
      Description = "Updated"
    };
    ContentTypeDto dto = new() { Id = contentType.EntityId };

    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);
    _fieldManager.Setup(x => x.FindAsync(payload.FieldType, nameof(payload.FieldType), _cancellationToken)).ReturnsAsync(fieldType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    ContentTypeDto result = await _handler.HandleAsync(
      new CreateOrReplaceFieldDefinitionCommand(contentType.EntityId, payload, existing.Id),
      _cancellationToken);

    Assert.Same(dto, result);
    FieldDefinition field = Assert.Single(contentType.Fields);
    Assert.Equal(existing.Id, field.Id);
    Assert.Equal(fieldType.Id, field.FieldTypeId);
    Assert.Equal("Headline", field.UniqueName.Value);
    Assert.Equal("Updated", field.Description?.Value);
    _fieldManager.Verify(x => x.FindAsync(payload.FieldType, nameof(payload.FieldType), _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw FieldTypeCannotBeChangedException when replacing with a different FieldType.")]
  public async Task Given_ExistingField_When_HandleAsyncWithDifferentFieldType_Then_FieldTypeCannotBeChangedException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldType originalFieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "String"), new StringSettings(1, 100, null));
    FieldDefinition existing = new FieldDefinitionBuilder()
      .WithFieldTypeId(originalFieldType.Id)
      .WithUniqueName("Title")
      .Build();
    contentType.SetField(existing);

    FieldType otherFieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "Boolean"), new BooleanSettings());
    CreateOrReplaceFieldDefinitionPayload payload = new(otherFieldType.EntityId.ToString(), "Title");

    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);
    _fieldManager.Setup(x => x.FindAsync(payload.FieldType, nameof(payload.FieldType), _cancellationToken)).ReturnsAsync(otherFieldType);

    FieldTypeCannotBeChangedException exception = await Assert.ThrowsAsync<FieldTypeCannotBeChangedException>(
      () => _handler.HandleAsync(
        new CreateOrReplaceFieldDefinitionCommand(contentType.EntityId, payload, existing.Id),
        _cancellationToken));

    Assert.Equal(existing.Id, exception.Data["FieldDefinitionId"]);
    Assert.Equal(originalFieldType.Id.EntityId, exception.Data["ExpectedFieldTypeId"]);
    Assert.Equal(otherFieldType.Id.EntityId, exception.Data["AttemptedFieldTypeId"]);
    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new(string.Empty, string.Empty);

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceFieldDefinitionCommand(Guid.NewGuid(), payload, null), _cancellationToken));

    _contentTypeRepository.Verify(x => x.LoadAsync(It.IsAny<ContentTypeId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when content type is missing.")]
  public async Task Given_MissingContentType_When_HandleAsync_Then_EntityNotFoundException()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new("string", "Title");
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CreateOrReplaceFieldDefinitionCommand(Guid.NewGuid(), payload, null), _cancellationToken));

    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
