using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Commands;
using Krakenar.Core.Fields.Queries;
using Moq;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldTypeServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly FieldTypeService _service;

  public FieldTypeServiceTests()
  {
    _service = new FieldTypeService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceFieldTypeCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceFieldTypePayload payload = new("Skills") { Boolean = new BooleanSettingsDto() };
    Guid id = Guid.NewGuid();
    CreateOrReplaceFieldTypeResult expected = new(new FieldTypeDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceFieldTypeCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceFieldTypeResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteFieldTypeCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    FieldTypeDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteFieldTypeCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    FieldTypeDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadFieldTypeQuery.")]
  public async Task Given_IdAndUniqueName_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    FieldTypeDto expected = new() { Id = id, UniqueName = "Skills" };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadFieldTypeQuery>(q => q.Id == id && q.UniqueName == "Skills"), default))
      .ReturnsAsync(expected);

    FieldTypeDto? result = await _service.ReadAsync(id, "Skills", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchFieldTypesQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchFieldTypesPayload payload = new();
    SearchResults<FieldTypeDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchFieldTypesQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<FieldTypeDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateFieldTypeCommand.")]
  public async Task Given_Payload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateFieldTypePayload payload = new() { UniqueName = "Keywords" };
    FieldTypeDto expected = new() { Id = id, UniqueName = "Keywords" };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateFieldTypeCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    FieldTypeDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
