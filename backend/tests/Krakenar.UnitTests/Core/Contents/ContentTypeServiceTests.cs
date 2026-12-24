using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Commands;
using Krakenar.Core.Contents.Queries;
using Krakenar.Core.Cqrs;
using Moq;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentTypeServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly ContentTypeService _service;

  public ContentTypeServiceTests()
  {
    _service = new ContentTypeService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceContentTypeCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceContentTypePayload payload = new("Page", isInvariant: true);
    Guid id = Guid.NewGuid();
    CreateOrReplaceContentTypeResult expected = new(new ContentTypeDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceContentTypeCommand>(c => c.Payload == payload && c.Payload.IsInvariant && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceContentTypeResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteContentTypeCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ContentTypeDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteContentTypeCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    ContentTypeDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadContentTypeQuery.")]
  public async Task Given_IdAndUniqueName_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    ContentTypeDto expected = new() { Id = id, UniqueName = "Page" };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadContentTypeQuery>(q => q.Id == id && q.UniqueName == "Page"), default))
      .ReturnsAsync(expected);

    ContentTypeDto? result = await _service.ReadAsync(id, "Page", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchContentTypesQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchContentTypesPayload payload = new() { IsInvariant = true };
    SearchResults<ContentTypeDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchContentTypesQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<ContentTypeDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateContentTypeCommand.")]
  public async Task Given_IdAndPayload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateContentTypePayload payload = new() { IsInvariant = true };
    ContentTypeDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateContentTypeCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    ContentTypeDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
