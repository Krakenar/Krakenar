using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Senders.Commands;
using Krakenar.Core.Senders.Queries;
using Moq;

namespace Krakenar.Core.Senders;

[Trait(Traits.Category, Categories.Unit)]
public class SenderServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly SenderService _service;

  public SenderServiceTests()
  {
    _service = new SenderService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceSenderCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceSenderPayload payload = new();
    Guid id = Guid.NewGuid();
    CreateOrReplaceSenderResult expected = new(new SenderDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceSenderCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceSenderResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteSenderCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    SenderDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteSenderCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    SenderDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadSenderQuery.")]
  public async Task Given_IdAndKind_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    SenderDto expected = new() { Id = id, Kind = SenderKind.Email };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadSenderQuery>(q => q.Id == id && q.Kind == SenderKind.Email), default))
      .ReturnsAsync(expected);

    SenderDto? result = await _service.ReadAsync(id, SenderKind.Email, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchSendersQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchSendersPayload payload = new();
    SearchResults<SenderDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchSendersQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<SenderDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SetDefaultAsync: it should execute SetDefaultSenderCommand.")]
  public async Task Given_Id_When_SetDefaultAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    SenderDto expected = new() { Id = id, IsDefault = true };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SetDefaultSenderCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    SenderDto result = await _service.SetDefaultAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateSenderCommand.")]
  public async Task Given_IdAndPayload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateSenderPayload payload = new();
    SenderDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateSenderCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    SenderDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
