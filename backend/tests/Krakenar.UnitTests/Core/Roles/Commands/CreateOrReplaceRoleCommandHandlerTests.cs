using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Roles.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleManager> _roleManager = new();
  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly Mock<IRoleRepository> _roleRepository = new();

  private readonly CreateOrReplaceRoleCommandHandler _handler;

  public CreateOrReplaceRoleCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CreateOrReplaceRoleCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _roleManager.Object,
      _roleQuerier.Object,
      _roleRepository.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _roleManager.Setup(x => x.SaveAsync(It.IsAny<Role>(), _cancellationToken)).Returns(Task.CompletedTask);
    _roleRepository.Setup(x => x.LoadAsync(It.IsAny<RoleId>(), _cancellationToken)).ReturnsAsync((Role?)null);
  }

  [Fact(DisplayName = "It should create a new role when no ID is provided.")]
  public async Task Given_NoId_When_HandleAsync_Then_Created()
  {
    CreateOrReplaceRolePayload payload = new("editor")
    {
      DisplayName = "Editor",
      Description = "Can edit content.",
      CustomAttributes = { ["scope"] = "articles" }
    };
    RoleDto dto = new() { UniqueName = "editor" };
    _roleQuerier.Setup(x => x.ReadAsync(It.IsAny<Role>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceRoleResult result = await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.Role);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateRole, _cancellationToken), Times.Once);
    _roleManager.Verify(x => x.SaveAsync(It.Is<Role>(r => r.UniqueName.Value == "editor" && r.DisplayName!.Value == "Editor"), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace an existing role when found by ID.")]
  public async Task Given_ExistingRole_When_HandleAsync_Then_Replaced()
  {
    Guid id = _faker.Random.Guid();
    RoleId roleId = new(realmId: null, id);
    Role role = new RoleBuilder().WithId(id).WithUniqueName("old-name").Build();
    _roleRepository.Setup(x => x.LoadAsync(roleId, _cancellationToken)).ReturnsAsync(role);

    CreateOrReplaceRolePayload payload = new("new-name")
    {
      DisplayName = "New Name"
    };
    RoleDto dto = new() { Id = id, UniqueName = "new-name" };
    _roleQuerier.Setup(x => x.ReadAsync(role, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceRoleResult result = await _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.Role);
    Assert.Equal("new-name", role.UniqueName.Value);
    Assert.Equal("New Name", role.DisplayName?.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, role, _cancellationToken), Times.Once);
    _roleManager.Verify(x => x.SaveAsync(role, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRolePayload payload = new(string.Empty);

    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRoleCommand(payload, Id: null), _cancellationToken));

    _roleManager.Verify(x => x.SaveAsync(It.IsAny<Role>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
