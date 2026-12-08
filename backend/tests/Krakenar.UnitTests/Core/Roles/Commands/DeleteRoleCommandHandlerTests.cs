using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Roles.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();

  private readonly DeleteRoleCommandHandler _handler;
  private readonly ActingParty _party;

  public DeleteRoleCommandHandlerTests()
  {
    _handler = new DeleteRoleCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _roleQuerier.Object,
      _roleRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, It.IsAny<Role>(), _cancellationToken)).Returns(Task.CompletedTask);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((Role?)null);
  }

  [Fact(DisplayName = "It should delete the role.")]
  public async Task Given_Role_When_HandleAsync_Then_Deleted()
  {
    Role role = new RoleBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    RoleDto dto = new()
    {
      Id = role.Id,
      UniqueName = role.UniqueName
    };
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(dto);

    RoleDto? result = await _handler.HandleAsync(new DeleteRoleCommand(role.Id), _cancellationToken);

    Assert.Same(dto, result);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, role, _cancellationToken), Times.Once);
    _roleQuerier.Verify(x => x.ReadAsync(role, _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.Remove(role), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the role was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => _handler.HandleAsync(new DeleteRoleCommand(id), _cancellationToken));
    Assert.Equal(Role.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);

    _roleRepository.Verify(x => x.LoadAsync(id, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.Remove(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not remove the role when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotRemoved()
  {
    Role role = new RoleBuilder().WithUniqueName("admin").Build();
    _roleRepository.Setup(x => x.LoadAsync(role.Id, _cancellationToken)).ReturnsAsync(role);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, role, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Delete, role.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(() => _handler.HandleAsync(new DeleteRoleCommand(role.Id), _cancellationToken));

    _roleQuerier.Verify(x => x.ReadAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.Remove(It.IsAny<Role>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
