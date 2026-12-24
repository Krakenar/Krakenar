using Krakenar.Contracts;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Messages.Commands;
using Krakenar.Core.Messages.Queries;
using Moq;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly MessageService _service;

  public MessageServiceTests()
  {
    _service = new MessageService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CancelAsync: it should execute CancelMessageCommand and return the result.")]
  public async Task Given_Id_When_CancelAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    MessageDto expected = new() { Id = id, Status = MessageStatus.Cancelled };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CancelMessageCommand>(c => c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    MessageDto result = await _service.CancelAsync(id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadMessageQuery with the cancellation token from options.")]
  public async Task Given_IdAndOptions_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    MessageDto expected = new() { Id = id, Subject = "Welcome" };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadMessageQuery>(q => q.Id == id), cts.Token))
      .ReturnsAsync(expected);

    MessageDto? result = await _service.ReadAsync(id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should return null when the query finds no message.")]
  public async Task Given_MissingMessage_When_ReadAsync_Then_Null()
  {
    Guid id = Guid.NewGuid();
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadMessageQuery>(q => q.Id == id), default))
      .ReturnsAsync((MessageDto?)null);

    MessageDto? result = await _service.ReadAsync(id, options: null);

    Assert.Null(result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchMessagesQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchMessagesPayload payload = new() { Status = MessageStatus.Succeeded };
    SearchResults<MessageDto> expected = new([new MessageDto { Subject = "Hello" }], 1);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchMessagesQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<MessageDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SendAsync: it should execute SendMessageCommand and return the result.")]
  public async Task Given_Payload_When_SendAsync_Then_CommandExecuted()
  {
    SendMessagePayload payload = new("Email", "Welcome");
    SendMessageResult expected = new([Guid.NewGuid()]);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SendMessageCommand>(c => c.Payload == payload), cts.Token))
      .ReturnsAsync(expected);

    SendMessageResult result = await _service.SendAsync(payload, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SendAsync: it should execute SendMessageCommand with the default cancellation token when options are omitted.")]
  public async Task Given_NullOptions_When_SendAsync_Then_DefaultTokenUsed()
  {
    SendMessagePayload payload = new("Email", "Welcome");
    SendMessageResult expected = new([Guid.NewGuid()]);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SendMessageCommand>(c => c.Payload == payload), default))
      .ReturnsAsync(expected);

    SendMessageResult result = await _service.SendAsync(payload, options: null);

    Assert.Same(expected, result);
  }
}
