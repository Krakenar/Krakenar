using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Core.ApiKeys.Commands;
using Krakenar.Core.ApiKeys.Queries;
using Krakenar.Core.Cqrs;
using Moq;

namespace Krakenar.Core.ApiKeys;

[Trait(Traits.Category, Categories.Unit)]
public class ApiKeyServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly ApiKeyService _service;

  public ApiKeyServiceTests()
  {
    _service = new ApiKeyService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "AssignRoleAsync: it should execute AssignApiKeyRoleCommand.")]
  public async Task Given_IdAndRole_When_AssignRoleAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ApiKeyDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<AssignApiKeyRoleCommand>(c => c.Id == id && c.Role == "admin"), default))
      .ReturnsAsync(expected);

    ApiKeyDto result = await _service.AssignRoleAsync(id, "admin", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "AuthenticateAsync: it should execute AuthenticateApiKeyCommand.")]
  public async Task Given_Payload_When_AuthenticateAsync_Then_CommandExecuted()
  {
    AuthenticateApiKeyPayload payload = new("x-api-key");
    ApiKeyDto expected = new();

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<AuthenticateApiKeyCommand>(c => c.Payload == payload), default))
      .ReturnsAsync(expected);

    ApiKeyDto result = await _service.AuthenticateAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceApiKeyCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceApiKeyPayload payload = new();
    Guid id = Guid.NewGuid();
    CreateOrReplaceApiKeyResult expected = new(new ApiKeyDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceApiKeyCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceApiKeyResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteApiKeyCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ApiKeyDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteApiKeyCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    ApiKeyDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadApiKeyQuery.")]
  public async Task Given_Id_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    ApiKeyDto expected = new() { Id = id };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadApiKeyQuery>(q => q.Id == id), default))
      .ReturnsAsync(expected);

    ApiKeyDto? result = await _service.ReadAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchApiKeysQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchApiKeysPayload payload = new();
    SearchResults<ApiKeyDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchApiKeysQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<ApiKeyDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UnassignRoleAsync: it should execute UnassignApiKeyRoleCommand.")]
  public async Task Given_IdAndRole_When_UnassignRoleAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ApiKeyDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UnassignApiKeyRoleCommand>(c => c.Id == id && c.Role == "admin"), default))
      .ReturnsAsync(expected);

    ApiKeyDto result = await _service.UnassignRoleAsync(id, "admin", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateApiKeyCommand.")]
  public async Task Given_IdAndPayload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateApiKeyPayload payload = new();
    ApiKeyDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateApiKeyCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    ApiKeyDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
