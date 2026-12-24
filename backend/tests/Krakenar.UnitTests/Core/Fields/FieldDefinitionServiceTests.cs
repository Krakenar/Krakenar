using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Commands;
using Moq;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldDefinitionServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly FieldDefinitionService _service;

  public FieldDefinitionServiceTests()
  {
    _service = new FieldDefinitionService(_commandBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceFieldDefinitionCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    Guid contentTypeId = Guid.NewGuid();
    Guid fieldId = Guid.NewGuid();
    CreateOrReplaceFieldDefinitionPayload payload = new("string", "Title");
    ContentTypeDto expected = new() { Id = contentTypeId };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(
        It.Is<CreateOrReplaceFieldDefinitionCommand>(c => c.ContentTypeId == contentTypeId && c.Payload == payload && c.FieldId == fieldId),
        cts.Token))
      .ReturnsAsync(expected);

    ContentTypeDto result = await _service.CreateOrReplaceAsync(contentTypeId, payload, fieldId, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteFieldDefinitionCommand.")]
  public async Task Given_Ids_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid contentTypeId = Guid.NewGuid();
    Guid fieldId = Guid.NewGuid();
    ContentTypeDto expected = new() { Id = contentTypeId };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteFieldDefinitionCommand>(c => c.ContentTypeId == contentTypeId && c.FieldId == fieldId), default))
      .ReturnsAsync(expected);

    ContentTypeDto result = await _service.DeleteAsync(contentTypeId, fieldId, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SwapAsync: it should execute SwapFieldDefinitionsCommand.")]
  public async Task Given_Payload_When_SwapAsync_Then_CommandExecuted()
  {
    Guid contentTypeId = Guid.NewGuid();
    SwapFieldDefinitionsPayload payload = new("Title", "Body");
    ContentTypeDto expected = new() { Id = contentTypeId };

    _commandBus.Setup(x => x.ExecuteAsync(
        It.Is<SwapFieldDefinitionsCommand>(c => c.ContentTypeId == contentTypeId && c.Payload == payload),
        default))
      .ReturnsAsync(expected);

    ContentTypeDto result = await _service.SwapAsync(contentTypeId, payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateFieldDefinitionCommand.")]
  public async Task Given_Payload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid contentTypeId = Guid.NewGuid();
    Guid fieldId = Guid.NewGuid();
    UpdateFieldDefinitionPayload payload = new() { UniqueName = "Headline" };
    ContentTypeDto expected = new() { Id = contentTypeId };

    _commandBus.Setup(x => x.ExecuteAsync(
        It.Is<UpdateFieldDefinitionCommand>(c => c.ContentTypeId == contentTypeId && c.FieldId == fieldId && c.Payload == payload),
        default))
      .ReturnsAsync(expected);

    ContentTypeDto result = await _service.UpdateAsync(contentTypeId, fieldId, payload, options: null);

    Assert.Same(expected, result);
  }
}
