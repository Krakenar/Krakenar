using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SwapFieldDefinitionsCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 18, 15, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly SwapFieldDefinitionsCommandHandler _handler;

  public SwapFieldDefinitionsCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SwapFieldDefinitionsCommandHandler(
      _applicationContext.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((Core.Realms.RealmId?)null);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should swap two field definitions.")]
  public async Task Given_TwoFields_When_HandleAsync_Then_Swapped()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition first = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    FieldDefinition second = new FieldDefinitionBuilder().WithUniqueName("Body").Build();
    contentType.SetField(first);
    contentType.SetField(second);
    contentType.ClearChanges();

    ContentTypeDto dto = new() { Id = contentType.EntityId };
    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    ContentTypeDto result = await _handler.HandleAsync(
      new SwapFieldDefinitionsCommand(contentType.EntityId, new SwapFieldDefinitionsPayload("Title", "Body")),
      _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal([second, first], contentType.Fields);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, contentType, _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(
        new SwapFieldDefinitionsCommand(Guid.NewGuid(), new SwapFieldDefinitionsPayload("Title", "Title")),
        _cancellationToken));

    _contentTypeRepository.Verify(x => x.LoadAsync(It.IsAny<ContentTypeId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when content type is missing.")]
  public async Task Given_MissingContentType_When_HandleAsync_Then_EntityNotFoundException()
  {
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(
        new SwapFieldDefinitionsCommand(Guid.NewGuid(), new SwapFieldDefinitionsPayload("Title", "Body")),
        _cancellationToken));
  }

  [Fact(DisplayName = "HandleAsync: it should throw FieldDefinitionNotFoundException when a field is missing.")]
  public async Task Given_MissingField_When_HandleAsync_Then_FieldDefinitionNotFoundException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition first = new FieldDefinitionBuilder().WithUniqueName("Title").Build();
    contentType.SetField(first);

    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);

    FieldDefinitionNotFoundException exception = await Assert.ThrowsAsync<FieldDefinitionNotFoundException>(
      () => _handler.HandleAsync(
        new SwapFieldDefinitionsCommand(contentType.EntityId, new SwapFieldDefinitionsPayload("Title", "Missing")),
        _cancellationToken));

    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal("Missing", exception.Data["AttemptedValue"]);
    Assert.Equal("Second", exception.Data["PropertyName"]);
    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
