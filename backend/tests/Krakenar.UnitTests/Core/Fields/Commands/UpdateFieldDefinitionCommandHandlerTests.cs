using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Fields.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateFieldDefinitionCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 18, 15, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly UpdateFieldDefinitionCommandHandler _handler;

  public UpdateFieldDefinitionCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new UpdateFieldDefinitionCommandHandler(
      _applicationContext.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((Core.Realms.RealmId?)null);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should update an existing field definition.")]
  public async Task Given_ExistingField_When_HandleAsync_Then_Updated()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    FieldDefinition existing = new FieldDefinitionBuilder()
      .WithUniqueName("Title")
      .WithDisplayName("Title")
      .Build();
    contentType.SetField(existing);
    contentType.ClearChanges();

    UpdateFieldDefinitionPayload payload = new()
    {
      UniqueName = "Headline",
      IsRequired = true,
      DisplayName = new Optional<string>(" Headline "),
      Placeholder = new Optional<string>("Enter a title")
    };
    ContentTypeDto dto = new() { Id = contentType.EntityId };

    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);
    _contentTypeQuerier.Setup(x => x.ReadAsync(contentType, _cancellationToken)).ReturnsAsync(dto);

    ContentTypeDto result = await _handler.HandleAsync(
      new UpdateFieldDefinitionCommand(contentType.EntityId, existing.Id, payload),
      _cancellationToken);

    Assert.Same(dto, result);
    FieldDefinition field = Assert.Single(contentType.Fields);
    Assert.Equal("Headline", field.UniqueName.Value);
    Assert.Equal("Headline", field.DisplayName?.Value);
    Assert.True(field.IsRequired);
    Assert.Equal("Enter a title", field.Placeholder?.Value);
    Assert.Equal(existing.FieldTypeId, field.FieldTypeId);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, contentType, _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateFieldDefinitionPayload payload = new() { UniqueName = "1Invalid" };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateFieldDefinitionCommand(Guid.NewGuid(), Guid.NewGuid(), payload), _cancellationToken));

    _contentTypeRepository.Verify(x => x.LoadAsync(It.IsAny<ContentTypeId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when content type is missing.")]
  public async Task Given_MissingContentType_When_HandleAsync_Then_EntityNotFoundException()
  {
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateFieldDefinitionCommand(Guid.NewGuid(), Guid.NewGuid(), new UpdateFieldDefinitionPayload()), _cancellationToken));
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when field definition is missing.")]
  public async Task Given_MissingField_When_HandleAsync_Then_EntityNotFoundException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Article").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentType.Id, _cancellationToken)).ReturnsAsync(contentType);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateFieldDefinitionCommand(contentType.EntityId, Guid.NewGuid(), new UpdateFieldDefinitionPayload()), _cancellationToken));

    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
