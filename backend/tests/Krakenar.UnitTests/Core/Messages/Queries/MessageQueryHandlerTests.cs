using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Messages.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class MessageQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Mock<IMessageQuerier> _messageQuerier = new();

  [Fact(DisplayName = "ReadMessage: it should return the message found by Id.")]
  public async Task Given_FoundMessage_When_Read_Then_Returned()
  {
    Guid id = Guid.NewGuid();
    MessageDto expected = new() { Id = id, Subject = "Welcome" };
    _messageQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);

    ReadMessageQueryHandler handler = new(_messageQuerier.Object);
    MessageDto? result = await handler.HandleAsync(new ReadMessageQuery(id), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadMessage: it should return null when no message matches.")]
  public async Task Given_NoMatch_When_Read_Then_Null()
  {
    Guid id = Guid.NewGuid();
    _messageQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync((MessageDto?)null);

    ReadMessageQueryHandler handler = new(_messageQuerier.Object);
    MessageDto? result = await handler.HandleAsync(new ReadMessageQuery(id), _cancellationToken);

    Assert.Null(result);
  }

  [Fact(DisplayName = "SearchMessages: it should validate payload and return search results.")]
  public async Task Given_ValidPayload_When_Search_Then_ResultsReturned()
  {
    SearchMessagesPayload payload = new()
    {
      Status = MessageStatus.Pending,
      Limit = SearchValidator<MessageSort>.MaximumLimit
    };
    SearchResults<MessageDto> expected = new([new MessageDto { Subject = "Demo" }], 1);
    _messageQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchMessagesQueryHandler handler = new(_messageQuerier.Object);
    SearchResults<MessageDto> result = await handler.HandleAsync(new SearchMessagesQuery(payload), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchMessages: it should throw ValidationException when Status is invalid.")]
  public async Task Given_InvalidStatus_When_Search_Then_ValidationException()
  {
    SearchMessagesPayload payload = new() { Status = (MessageStatus)999 };
    SearchMessagesQueryHandler handler = new(_messageQuerier.Object);

    await Assert.ThrowsAsync<ValidationException>(
      () => handler.HandleAsync(new SearchMessagesQuery(payload), _cancellationToken));

    _messageQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchMessagesPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SearchMessages: it should throw ValidationException when Limit exceeds the maximum.")]
  public async Task Given_LimitOverMaximum_When_Search_Then_ValidationException()
  {
    SearchMessagesPayload payload = new() { Limit = SearchValidator<MessageSort>.MaximumLimit + 1 };
    SearchMessagesQueryHandler handler = new(_messageQuerier.Object);

    await Assert.ThrowsAsync<ValidationException>(
      () => handler.HandleAsync(new SearchMessagesQuery(payload), _cancellationToken));
  }
}
