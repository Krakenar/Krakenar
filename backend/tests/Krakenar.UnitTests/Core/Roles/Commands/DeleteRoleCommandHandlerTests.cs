using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Roles;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Roles.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApiKeyRepository> _apiKeyRepository = new();
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly DeleteRoleCommandHandler _handler;

  public DeleteRoleCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteRoleCommandHandler(
      _apiKeyRepository.Object,
      _applicationContext.Object,
      _permissionService.Object,
      _roleQuerier.Object,
      _roleRepository.Object,
      _userRepository.Object);

    _apiKeyRepository.Setup(x => x.LoadAsync(It.IsAny<RoleId>(), _cancellationToken)).ReturnsAsync([]);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<RoleId>(), _cancellationToken)).ReturnsAsync((Role?)null);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<RoleId>(), _cancellationToken)).ReturnsAsync([]);
  }

  [Fact(DisplayName = "HandleAsync: it should delete the role, unassign it from API keys and users, and return the DTO.")]
  public async Task Given_Role_When_HandleAsync_Then_Deleted()
  {
    Guid id = _faker.Random.Guid();
    RoleId roleId = new(realmId: null, id);
    Role role = new RoleBuilder().WithId(id).WithUniqueName("editor").Build();
    RoleDto dto = new() { Id = id, UniqueName = "editor" };

    _roleRepository.Setup(x => x.LoadAsync(roleId, _cancellationToken)).ReturnsAsync(role);
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(dto);

    RoleDto result = await _handler.HandleAsync(new DeleteRoleCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(role.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, role, _cancellationToken), Times.Once);
    _apiKeyRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<ApiKey>>(), _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<User>>(), _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.SaveAsync(role, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the role is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteRoleCommand(id), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.SaveAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
