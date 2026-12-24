using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Users.Commands;
using Krakenar.Core.Users.Queries;
using Moq;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly UserService _service;

  public UserServiceTests()
  {
    _service = new UserService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "AssignRoleAsync: it should execute AssignUserRoleCommand.")]
  public async Task Given_IdAndRole_When_AssignRoleAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<AssignUserRoleCommand>(c => c.Id == id && c.Role == "admin"), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.AssignRoleAsync(id, "admin", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "AuthenticateAsync: it should execute AuthenticateUserCommand.")]
  public async Task Given_Payload_When_AuthenticateAsync_Then_CommandExecuted()
  {
    AuthenticateUserPayload payload = new();
    UserDto expected = new();

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<AuthenticateUserCommand>(c => c.Payload == payload), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.AuthenticateAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ChangePasswordAsync: it should execute ChangeUserPasswordCommand.")]
  public async Task Given_IdAndPayload_When_ChangePasswordAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ChangeUserPasswordPayload payload = new();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<ChangeUserPasswordCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.ChangePasswordAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceUserCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceUserPayload payload = new();
    Guid id = Guid.NewGuid();
    CreateOrReplaceUserResult expected = new(new UserDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceUserCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceUserResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteUserCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteUserCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DisableAsync: it should execute DisableUserCommand.")]
  public async Task Given_Id_When_DisableAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DisableUserCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.DisableAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "EnableAsync: it should execute EnableUserCommand.")]
  public async Task Given_Id_When_EnableAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<EnableUserCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.EnableAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadUserQuery.")]
  public async Task Given_Criteria_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    CustomIdentifierDto identifier = new("Google", "sub-123");
    UserDto expected = new() { Id = id };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadUserQuery>(q => q.Id == id && q.UniqueName == "alice" && q.CustomIdentifier == identifier), default))
      .ReturnsAsync(expected);

    UserDto? result = await _service.ReadAsync(id, "alice", identifier, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "RemoveIdentifierAsync: it should execute RemoveUserIdentifierCommand.")]
  public async Task Given_IdAndKey_When_RemoveIdentifierAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<RemoveUserIdentifierCommand>(c => c.Id == id && c.Key == "Google"), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.RemoveIdentifierAsync(id, "Google", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ResetPasswordAsync: it should execute ResetUserPasswordCommand.")]
  public async Task Given_IdAndPayload_When_ResetPasswordAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ResetUserPasswordPayload payload = new();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<ResetUserPasswordCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.ResetPasswordAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SaveIdentifierAsync: it should execute SaveUserIdentifierCommand.")]
  public async Task Given_IdKeyAndPayload_When_SaveIdentifierAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    SaveUserIdentifierPayload payload = new("sub-123");
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SaveUserIdentifierCommand>(c => c.Id == id && c.Key == "Google" && c.Payload == payload), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.SaveIdentifierAsync(id, "Google", payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchUsersQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchUsersPayload payload = new();
    SearchResults<UserDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchUsersQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<UserDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SignOutAsync: it should execute SignOutUserCommand.")]
  public async Task Given_Id_When_SignOutAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SignOutUserCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.SignOutAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UnassignAsync: it should execute UnassignUserRoleCommand.")]
  public async Task Given_IdAndRole_When_UnassignAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UnassignUserRoleCommand>(c => c.Id == id && c.Role == "admin"), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.UnassignAsync(id, "admin", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateUserCommand.")]
  public async Task Given_IdAndPayload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateUserPayload payload = new();
    UserDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateUserCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    UserDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
