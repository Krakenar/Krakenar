using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Users;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Moq;

namespace Krakenar.Core.Users.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UnassignUserRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleManager> _roleManager = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly UnassignUserRoleCommandHandler _handler;
  private readonly ActingParty _party;

  public UnassignUserRoleCommandHandlerTests()
  {
    _handler = new UnassignUserRoleCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _roleManager.Object,
      _userQuerier.Object,
      _userRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(Actions.UnassignRole, It.IsAny<User>(), _cancellationToken)).Returns(Task.CompletedTask);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((User?)null);
  }

  [Fact(DisplayName = "It should unassign the role.")]
  public async Task Given_AssignedRole_When_HandleAsync_Then_Unassigned()
  {
    User user = new UserBuilder().WithUniqueName(_faker.Internet.UserName()).Build();
    Role role = new RoleBuilder().WithUniqueName("editor").WithId(_faker.Random.Guid()).Build();
    Role other = new RoleBuilder().WithUniqueName("guest").Build();
    user.Assign(role);
    user.Assign(other);
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _roleManager.Setup(x => x.FindAsync("editor", "Role", _cancellationToken)).ReturnsAsync(role);
    UserDto dto = new() { Id = user.Id, UniqueName = user.UniqueName };
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(dto);

    UserDto result = await _handler.HandleAsync(new UnassignUserRoleCommand(user.Id, "editor"), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Same(other, Assert.Single(user.Roles));
    _permissionService.Verify(x => x.CheckAsync(Actions.UnassignRole, user, _cancellationToken), Times.Once);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should remove a role matched by its entity identity.")]
  public async Task Given_SameIdentity_When_HandleAsync_Then_Removed()
  {
    Guid id = _faker.Random.Guid();
    Role assigned = new RoleBuilder().WithUniqueName("editor").WithId(id).Build();
    Role loaded = new RoleBuilder().WithUniqueName("editor").WithId(id).Build();
    User user = new UserBuilder().WithUniqueName("admin").Build();
    user.Assign(assigned);
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _roleManager.Setup(x => x.FindAsync(id.ToString(), "Role", _cancellationToken)).ReturnsAsync(loaded);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });

    await _handler.HandleAsync(new UnassignUserRoleCommand(user.Id, id.ToString()), _cancellationToken);

    Assert.Empty(user.Roles);
  }

  [Fact(DisplayName = "It should save a role that is not assigned.")]
  public async Task Given_NotAssigned_When_HandleAsync_Then_Saved()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _roleManager.Setup(x => x.FindAsync("editor", "Role", _cancellationToken)).ReturnsAsync(role);
    _userQuerier.Setup(x => x.ReadAsync(user, _cancellationToken)).ReturnsAsync(new UserDto { Id = user.Id });

    Assert.NotNull(await _handler.HandleAsync(new UnassignUserRoleCommand(user.Id, "editor"), _cancellationToken));

    Assert.Empty(user.Roles);
    _userRepository.Verify(x => x.Update(user), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Realm realm = new RealmBuilder().WithId(_faker.Random.Guid()).Build();
    _applicationContext.SetupGet(x => x.Realm).Returns(realm);
    Guid id = _faker.Random.Guid();

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UnassignUserRoleCommand(id, "editor"), _cancellationToken));

    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
    _roleManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
  }

  [Fact(DisplayName = "It should not unassign the role when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotUnassigned()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    user.Assign(role);
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _permissionService.Setup(x => x.CheckAsync(Actions.UnassignRole, user, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.UnassignRole, user.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new UnassignUserRoleCommand(user.Id, "editor"), _cancellationToken));

    Assert.Same(role, Assert.Single(user.Roles));
    _roleManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the user when the role was not found.")]
  public async Task Given_MissingRole_When_HandleAsync_Then_NotSaved()
  {
    User user = new UserBuilder().WithUniqueName("admin").Build();
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    user.Assign(role);
    _userRepository.Setup(x => x.LoadAsync(user.Id, _cancellationToken)).ReturnsAsync(user);
    _roleManager.Setup(x => x.FindAsync("missing", "Role", _cancellationToken))
      .ThrowsAsync(new EntityNotFoundException(realmId: null, Role.EntityType, "missing", "Role"));

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UnassignUserRoleCommand(user.Id, "missing"), _cancellationToken));

    Assert.Same(role, Assert.Single(user.Roles));
    _userRepository.Verify(x => x.Update(It.IsAny<User>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }
}
