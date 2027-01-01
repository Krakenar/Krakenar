using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Moq;

namespace Krakenar.Core.Senders.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class SenderQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<ISenderQuerier> _senderQuerier = new();

  public SenderQueryHandlerTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ReadSender: it should return the sender found by Id and/or Kind.")]
  public async Task Given_FoundSender_When_Read_Then_Returned()
  {
    Guid id = Guid.NewGuid();
    SenderDto expected = new() { Id = id, Kind = SenderKind.Email };
    _senderQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);
    _senderQuerier.Setup(x => x.ReadDefaultAsync(SenderKind.Email, _cancellationToken)).ReturnsAsync(expected);

    ReadSenderQueryHandler handler = new(_senderQuerier.Object);
    SenderDto? result = await handler.HandleAsync(new ReadSenderQuery(id, SenderKind.Email), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadSender: it should return null when no sender matches.")]
  public async Task Given_NoMatch_When_Read_Then_Null()
  {
    ReadSenderQueryHandler handler = new(_senderQuerier.Object);

    SenderDto? result = await handler.HandleAsync(new ReadSenderQuery(Id: null, Kind: null), _cancellationToken);

    Assert.Null(result);
  }

  [Fact(DisplayName = "ReadSender: it should throw TooManyResultsException when Id and Kind match different senders.")]
  public async Task Given_MultipleMatches_When_Read_Then_TooManyResultsException()
  {
    Guid id1 = Guid.NewGuid();
    Guid id2 = Guid.NewGuid();
    _senderQuerier.Setup(x => x.ReadAsync(id1, _cancellationToken)).ReturnsAsync(new SenderDto { Id = id1 });
    _senderQuerier.Setup(x => x.ReadDefaultAsync(SenderKind.Email, _cancellationToken)).ReturnsAsync(new SenderDto { Id = id2 });

    ReadSenderQueryHandler handler = new(_senderQuerier.Object);

    await Assert.ThrowsAsync<TooManyResultsException<SenderDto>>(
      () => handler.HandleAsync(new ReadSenderQuery(id1, SenderKind.Email), _cancellationToken));
  }

  [Fact(DisplayName = "SearchSenders: it should validate payload and return search results.")]
  public async Task Given_ValidPayload_When_Search_Then_ResultsReturned()
  {
    SearchSendersPayload payload = new() { Kind = SenderKind.Email, Provider = SenderProvider.SendGrid };
    SearchResults<SenderDto> expected = new([new SenderDto { Kind = SenderKind.Email }], 1);
    _senderQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchSendersQueryHandler handler = new(_senderQuerier.Object);
    SearchResults<SenderDto> result = await handler.HandleAsync(new SearchSendersQuery(payload), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchSenders: it should throw ValidationException when Kind or Provider is invalid.")]
  public async Task Given_InvalidFilter_When_Search_Then_ValidationException()
  {
    SearchSendersPayload payload = new() { Kind = (SenderKind)999 };
    SearchSendersQueryHandler handler = new(_senderQuerier.Object);

    await Assert.ThrowsAsync<ValidationException>(
      () => handler.HandleAsync(new SearchSendersQuery(payload), _cancellationToken));
  }
}
