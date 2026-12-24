using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Templates.Commands;
using Krakenar.Core.Templates.Queries;
using Moq;

namespace Krakenar.Core.Templates;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly TemplateService _service;

  public TemplateServiceTests()
  {
    _service = new TemplateService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceTemplateCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceTemplatePayload payload = new() { UniqueName = "Welcome" };
    Guid id = Guid.NewGuid();
    CreateOrReplaceTemplateResult expected = new(new TemplateDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceTemplateCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceTemplateResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteTemplateCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    TemplateDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteTemplateCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    TemplateDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadTemplateQuery.")]
  public async Task Given_IdAndUniqueName_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    TemplateDto expected = new() { Id = id, UniqueName = "Welcome" };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadTemplateQuery>(q => q.Id == id && q.UniqueName == "Welcome"), default))
      .ReturnsAsync(expected);

    TemplateDto? result = await _service.ReadAsync(id, "Welcome", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchTemplatesQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchTemplatesPayload payload = new();
    SearchResults<TemplateDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchTemplatesQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<TemplateDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateTemplateCommand.")]
  public async Task Given_IdAndPayload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateTemplatePayload payload = new() { UniqueName = "WelcomeV2" };
    TemplateDto expected = new() { Id = id, UniqueName = "WelcomeV2" };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateTemplateCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    TemplateDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
