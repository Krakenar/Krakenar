using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Roles.Commands;
using Krakenar.Core.Roles.Queries;
using Moq;

namespace Krakenar.Core.Roles;

[Trait(Traits.Category, Categories.Unit)]
public class RoleServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly RoleService _service;

  public RoleServiceTests()
  {
    _service = new RoleService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceRoleCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceRolePayload payload = new("admin");
    Guid id = Guid.NewGuid();
    CreateOrReplaceRoleResult expected = new(new RoleDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceRoleCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceRoleResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteRoleCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    RoleDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteRoleCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    RoleDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadRoleQuery.")]
  public async Task Given_IdAndUniqueName_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    RoleDto expected = new() { Id = id, UniqueName = "admin" };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadRoleQuery>(q => q.Id == id && q.UniqueName == "admin"), default))
      .ReturnsAsync(expected);

    RoleDto? result = await _service.ReadAsync(id, "admin", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchRolesQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchRolesPayload payload = new();
    SearchResults<RoleDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchRolesQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<RoleDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateRoleCommand.")]
  public async Task Given_IdAndPayload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateRolePayload payload = new();
    RoleDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateRoleCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    RoleDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
