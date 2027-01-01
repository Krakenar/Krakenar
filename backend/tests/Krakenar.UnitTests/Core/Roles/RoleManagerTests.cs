using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Roles;

[Trait(Traits.Category, Categories.Unit)]
public class RoleManagerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();

  private readonly RoleManager _manager;

  public RoleManagerTests()
  {
    _cancellationToken = default;
    _manager = new RoleManager(_applicationContext.Object, _roleQuerier.Object, _roleRepository.Object);
  }

  [Fact(DisplayName = "FindAsync: it should load the role by RoleId when the input is a Guid.")]
  public async Task Given_GuidFound_When_FindAsync_Then_Returned()
  {
    Guid id = _faker.Random.Guid();
    RoleId roleId = new(realmId: null, id);
    Role role = new RoleBuilder().WithId(id).WithUniqueName("admin").Build();
    _roleRepository.Setup(x => x.LoadAsync(roleId, _cancellationToken)).ReturnsAsync(role);

    Role result = await _manager.FindAsync(id.ToString(), "Role", _cancellationToken);

    Assert.Same(role, result);
    _roleRepository.Verify(x => x.LoadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "FindAsync: it should fall back to unique name when not found by Guid.")]
  public async Task Given_UniqueName_When_FindAsync_Then_Returned()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    _roleRepository.Setup(x => x.LoadAsync("editor", _cancellationToken)).ReturnsAsync(role);

    Role result = await _manager.FindAsync("editor", "Role", _cancellationToken);

    Assert.Same(role, result);
  }

  [Fact(DisplayName = "FindAsync: it should throw EntityNotFoundException when the role is not found.")]
  public async Task Given_NotFound_When_FindAsync_Then_EntityNotFoundException()
  {
    _roleRepository.Setup(x => x.LoadAsync("missing", _cancellationToken)).ReturnsAsync((Role?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _manager.FindAsync("missing", "Role", _cancellationToken));
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when no conflicting role exists.")]
  public async Task Given_NoConflict_When_SaveAsync_Then_Succeeds()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    _roleQuerier.Setup(x => x.FindIdAsync("editor", _cancellationToken)).ReturnsAsync((RoleId?)null);

    await _manager.SaveAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync("editor", _cancellationToken), Times.Once);
    _roleRepository.Verify(x => x.SaveAsync(role, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when the found ID matches the same role.")]
  public async Task Given_SameRoleId_When_SaveAsync_Then_Succeeds()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    _roleQuerier.Setup(x => x.FindIdAsync("editor", _cancellationToken)).ReturnsAsync(role.Id);

    await _manager.SaveAsync(role, _cancellationToken);

    _roleRepository.Verify(x => x.SaveAsync(role, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw UniqueNameAlreadyUsedException when another role uses the unique name.")]
  public async Task Given_Conflict_When_SaveAsync_Then_UniqueNameAlreadyUsedException()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    RoleId conflictId = RoleId.NewId(realmId: null);
    _roleQuerier.Setup(x => x.FindIdAsync("editor", _cancellationToken)).ReturnsAsync(conflictId);

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(() => _manager.SaveAsync(role, _cancellationToken));

    _roleRepository.Verify(x => x.SaveAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should skip uniqueness check when the unique name did not change.")]
  public async Task Given_NoUniqueNameChange_When_SaveAsync_Then_QuerierNotCalled()
  {
    Role role = new RoleBuilder().WithUniqueName("editor").Build();
    role.ClearChanges();

    await _manager.SaveAsync(role, _cancellationToken);

    _roleQuerier.Verify(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleRepository.Verify(x => x.SaveAsync(role, _cancellationToken), Times.Once);
  }
}
