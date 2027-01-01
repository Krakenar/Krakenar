using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Roles.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleManager> _roleManager = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();

  private readonly UpdateRoleCommandHandler _handler;

  public UpdateRoleCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new UpdateRoleCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _roleManager.Object,
      _roleQuerier.Object,
      _roleRepository.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _roleManager.Setup(x => x.SaveAsync(It.IsAny<Role>(), _cancellationToken)).Returns(Task.CompletedTask);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<RoleId>(), _cancellationToken)).ReturnsAsync((Role?)null);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the role is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(id, new UpdateRolePayload()), _cancellationToken));

    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleManager.Verify(x => x.SaveAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update the role and return the DTO.")]
  public async Task Given_Role_When_HandleAsync_Then_Updated()
  {
    Guid id = _faker.Random.Guid();
    RoleId roleId = new(realmId: null, id);
    Role role = new RoleBuilder().WithId(id).WithUniqueName("editor").Build();
    _roleRepository.Setup(x => x.LoadAsync(roleId, _cancellationToken)).ReturnsAsync(role);

    UpdateRolePayload payload = new()
    {
      UniqueName = "moderator",
      DisplayName = new Optional<string>("Moderator"),
      Description = new Optional<string>("Can moderate content."),
      CustomAttributes = new() { ["scope"] = "comments" }
    };
    RoleDto dto = new() { Id = id, UniqueName = "moderator" };
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(dto);

    RoleDto result = await _handler.HandleAsync(new UpdateRoleCommand(id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("moderator", role.UniqueName.Value);
    Assert.Equal("Moderator", role.DisplayName?.Value);
    Assert.Equal("Can moderate content.", role.Description?.Value);
    Assert.Equal("comments", role.CustomAttributes[new Identifier("scope")].Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, role, _cancellationToken), Times.Once);
    _roleManager.Verify(x => x.SaveAsync(role, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateRolePayload payload = new()
    {
      UniqueName = "invalid name with spaces!"
    };

    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new UpdateRoleCommand(_faker.Random.Guid(), payload), _cancellationToken));

    _roleRepository.Verify(x => x.LoadAsync(It.IsAny<RoleId>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
