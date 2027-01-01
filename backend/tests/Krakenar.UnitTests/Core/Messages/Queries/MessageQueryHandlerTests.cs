using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Encryption;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Messages.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class MessageQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly Mock<IMessageQuerier> _messageQuerier = new();

  public MessageQueryHandlerTests()
  {
    _cancellationToken = default;
    _encryptionManager.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string value) => value.StartsWith("enc:", StringComparison.Ordinal) ? value["enc:".Length..] : value);
  }

  [Fact(DisplayName = "ReadMessage: it should decrypt variables and body text when the message is found.")]
  public async Task Given_FoundMessage_When_Read_Then_DecryptedAndReturned()
  {
    Guid id = Guid.NewGuid();
    MessageDto expected = new()
    {
      Id = id,
      Subject = "Welcome",
      Body = new TemplateContentDto("text/plain", "enc:Hello Ada"),
      Variables =
      {
        ["first_name"] = "enc:Ada",
        ["last_name"] = "enc:Lovelace"
      }
    };
    _messageQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);

    ReadMessageQueryHandler handler = new(_encryptionManager.Object, _messageQuerier.Object);
    MessageDto? result = await handler.HandleAsync(new ReadMessageQuery(id), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Equal("Hello Ada", result!.Body.Text);
    Assert.Equal("Ada", result.Variables["first_name"]);
    Assert.Equal("Lovelace", result.Variables["last_name"]);
    _encryptionManager.Verify(x => x.Decrypt("enc:Hello Ada"), Times.Once);
    _encryptionManager.Verify(x => x.Decrypt("enc:Ada"), Times.Once);
    _encryptionManager.Verify(x => x.Decrypt("enc:Lovelace"), Times.Once);
  }

  [Fact(DisplayName = "ReadMessage: it should decrypt an empty body when there are no variables.")]
  public async Task Given_NoVariables_When_Read_Then_BodyDecrypted()
  {
    Guid id = Guid.NewGuid();
    MessageDto expected = new()
    {
      Id = id,
      Body = new TemplateContentDto("text/html", "enc:")
    };
    _messageQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);
    _encryptionManager.Setup(x => x.Decrypt("enc:")).Returns(string.Empty);

    ReadMessageQueryHandler handler = new(_encryptionManager.Object, _messageQuerier.Object);
    MessageDto? result = await handler.HandleAsync(new ReadMessageQuery(id), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Empty(result!.Variables);
    Assert.Equal(string.Empty, result.Body.Text);
    _encryptionManager.Verify(x => x.Decrypt("enc:"), Times.Once);
  }

  [Fact(DisplayName = "ReadMessage: it should return null when no message matches.")]
  public async Task Given_NoMatch_When_Read_Then_Null()
  {
    Guid id = Guid.NewGuid();
    _messageQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync((MessageDto?)null);

    ReadMessageQueryHandler handler = new(_encryptionManager.Object, _messageQuerier.Object);
    MessageDto? result = await handler.HandleAsync(new ReadMessageQuery(id), _cancellationToken);

    Assert.Null(result);
    _encryptionManager.Verify(x => x.Decrypt(It.IsAny<string>()), Times.Never);
  }

  [Fact(DisplayName = "SearchMessages: it should clear variables and body text on each result.")]
  public async Task Given_ValidPayload_When_Search_Then_SensitiveContentCleared()
  {
    SearchMessagesPayload payload = new()
    {
      Status = MessageStatus.Pending,
      Limit = SearchValidator<MessageSort>.MaximumLimit
    };
    MessageDto first = new()
    {
      Subject = "Demo",
      Body = new TemplateContentDto("text/plain", "enc:secret-body"),
      Variables = { ["token"] = "enc:secret-token" },
      ResultData = { ["id"] = "sg-1" }
    };
    MessageDto second = new()
    {
      Subject = "Other",
      Body = new TemplateContentDto("text/html", "<p>visible</p>")
    };
    SearchResults<MessageDto> expected = new([first, second], 2);
    _messageQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchMessagesQueryHandler handler = new(_messageQuerier.Object);
    SearchResults<MessageDto> result = await handler.HandleAsync(new SearchMessagesQuery(payload), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Empty(first.Variables);
    Assert.Equal(string.Empty, first.Body.Text);
    Assert.Empty(second.Variables);
    Assert.Equal(string.Empty, second.Body.Text);
    Assert.Equal("text/plain", first.Body.Type);
    Assert.Equal("text/html", second.Body.Type);
    Assert.Equal("sg-1", first.ResultData["id"]);
  }

  [Fact(DisplayName = "SearchMessages: it should return empty results without clearing when there are no items.")]
  public async Task Given_EmptyResults_When_Search_Then_EmptyReturned()
  {
    SearchMessagesPayload payload = new();
    SearchResults<MessageDto> expected = new([], 0);
    _messageQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchMessagesQueryHandler handler = new(_messageQuerier.Object);
    SearchResults<MessageDto> result = await handler.HandleAsync(new SearchMessagesQuery(payload), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Empty(result.Items);
    Assert.Equal(0, result.Total);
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
