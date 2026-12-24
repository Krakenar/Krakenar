using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Commands;
using Krakenar.Core.Contents.Queries;
using Krakenar.Core.Cqrs;
using Moq;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly ContentService _service;

  public ContentServiceTests()
  {
    _service = new ContentService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceContentCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home");
    Guid id = Guid.NewGuid();
    CreateOrReplaceContentResult expected = new(new ContentDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceContentCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceContentResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should use the default cancellation token when options are omitted.")]
  public async Task Given_NoOptions_When_CreateOrReplaceAsync_Then_DefaultCancellationToken()
  {
    CreateOrReplaceContentPayload payload = new("Page", "Home");
    CreateOrReplaceContentResult expected = new(new ContentDto { Id = Guid.NewGuid() }, Created: true);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceContentCommand>(c => c.Payload == payload && c.Id == null), default))
      .ReturnsAsync(expected);

    CreateOrReplaceContentResult result = await _service.CreateOrReplaceAsync(payload, id: null, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteContentCommand.")]
  public async Task Given_IdAndLanguage_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ContentDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteContentCommand>(c => c.Id == id && c.Language == "en"), default))
      .ReturnsAsync(expected);

    ContentDto result = await _service.DeleteAsync(id, "en", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "PublishAsync: it should execute PublishContentCommand.")]
  public async Task Given_IdAndLanguage_When_PublishAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ContentDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<PublishContentCommand>(c => c.Id == id && c.Language == "en"), default))
      .ReturnsAsync(expected);

    ContentDto result = await _service.PublishAsync(id, "en", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "PublishAsync: it should forward the request cancellation token.")]
  public async Task Given_Options_When_PublishAsync_Then_CancellationTokenForwarded()
  {
    Guid id = Guid.NewGuid();
    ContentDto expected = new() { Id = id };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<PublishContentCommand>(c => c.Id == id && c.Language == null), cts.Token))
      .ReturnsAsync(expected);

    ContentDto result = await _service.PublishAsync(id, language: null, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadContentQuery.")]
  public async Task Given_Id_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    ContentDto expected = new() { Id = id };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadContentQuery>(q => q.Id == id), default))
      .ReturnsAsync(expected);

    ContentDto? result = await _service.ReadAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SaveLocaleAsync: it should execute SaveContentLocaleCommand.")]
  public async Task Given_IdLanguageAndPayload_When_SaveLocaleAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    SaveContentLocalePayload payload = new("Home");
    ContentDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SaveContentLocaleCommand>(c => c.Id == id && c.Language == "fr" && c.Payload == payload), default))
      .ReturnsAsync(expected);

    ContentDto result = await _service.SaveLocaleAsync(id, "fr", payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SaveLocaleAsync: it should forward the request cancellation token.")]
  public async Task Given_Options_When_SaveLocaleAsync_Then_CancellationTokenForwarded()
  {
    Guid id = Guid.NewGuid();
    SaveContentLocalePayload payload = new("Home");
    ContentDto expected = new() { Id = id };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SaveContentLocaleCommand>(c => c.Id == id && c.Language == "en" && c.Payload == payload), cts.Token))
      .ReturnsAsync(expected);

    ContentDto result = await _service.SaveLocaleAsync(id, "en", payload, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchLocalesAsync: it should execute SearchContentLocalesQuery.")]
  public async Task Given_Payload_When_SearchLocalesAsync_Then_QueryExecuted()
  {
    SearchContentLocalesPayload payload = new() { ContentTypeId = Guid.NewGuid() };
    SearchResults<ContentLocaleDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchContentLocalesQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<ContentLocaleDto> result = await _service.SearchLocalesAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UnpublishAsync: it should execute UnpublishContentCommand.")]
  public async Task Given_IdAndLanguage_When_UnpublishAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ContentDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UnpublishContentCommand>(c => c.Id == id && c.Language == "invariant"), default))
      .ReturnsAsync(expected);

    ContentDto result = await _service.UnpublishAsync(id, "invariant", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UnpublishAsync: it should forward the request cancellation token.")]
  public async Task Given_Options_When_UnpublishAsync_Then_CancellationTokenForwarded()
  {
    Guid id = Guid.NewGuid();
    ContentDto expected = new() { Id = id };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UnpublishContentCommand>(c => c.Id == id && c.Language == "fr"), cts.Token))
      .ReturnsAsync(expected);

    ContentDto result = await _service.UnpublishAsync(id, "fr", options.Object);

    Assert.Same(expected, result);
  }
}
