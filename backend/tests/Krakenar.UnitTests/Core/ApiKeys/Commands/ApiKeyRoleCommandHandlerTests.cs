using Krakenar.Builders;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Moq;

namespace Krakenar.Core.ApiKeys.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class ApiKeyRoleCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;

  private readonly Mock<IApiKeyQuerier> _apiKeyQuerier = new();
  private readonly Mock<IApiKeyRepository> _apiKeyRepository = new();
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRoleManager> _roleManager = new();

  private readonly AssignApiKeyRoleCommandHandler _assignHandler;
  private readonly UnassignApiKeyRoleCommandHandler _unassignHandler;
  private readonly DeleteApiKeyCommandHandler _deleteHandler;

  public ApiKeyRoleCommandHandlerTests()
  {
    _cancellationToken = default;
    _assignHandler = new AssignApiKeyRoleCommandHandler(
      _apiKeyQuerier.Object,
      _apiKeyRepository.Object,
      _applicationContext.Object,
      _permissionService.Object,
      _roleManager.Object);

    _unassignHandler = new UnassignApiKeyRoleCommandHandler(
      _apiKeyQuerier.Object,
      _apiKeyRepository.Object,
      _applicationContext.Object,
      _permissionService.Object,
      _roleManager.Object);

    _deleteHandler = new DeleteApiKeyCommandHandler(
      _apiKeyQuerier.Object,
      _apiKeyRepository.Object,
      _applicationContext.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Party).Returns(new ActingPartyBuilder().WithPrincipal(ActorId.System).Build());
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(DateTime.UtcNow);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "AssignApiKeyRole: it should assign the role and save the API key.")]
  public async Task Given_ApiKeyAndRole_When_Assign_Then_RoleAssigned()
  {
    ApiKey apiKey = new(ApiKeyId.NewId(null), new FakePassword("hashed"), new DisplayName("CI"));
    Role role = new RoleBuilder().WithUniqueName("reader").Build();
    ApiKeyDto dto = new() { Id = apiKey.EntityId };

    _apiKeyRepository.Setup(x => x.LoadAsync(apiKey.Id, _cancellationToken)).ReturnsAsync(apiKey);
    _roleManager.Setup(x => x.FindAsync("reader", "Role", _cancellationToken)).ReturnsAsync(role);
    _apiKeyQuerier.Setup(x => x.ReadAsync(apiKey, _cancellationToken)).ReturnsAsync(dto);

    ApiKeyDto result = await _assignHandler.HandleAsync(new AssignApiKeyRoleCommand(apiKey.EntityId, "reader"), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(apiKey.HasRole(role));
    _permissionService.Verify(x => x.CheckAsync(Actions.AssignRole, apiKey, _cancellationToken), Times.Once);
    _apiKeyRepository.Verify(x => x.SaveAsync(apiKey, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "UnassignApiKeyRole: it should unassign the role and save the API key.")]
  public async Task Given_AssignedRole_When_Unassign_Then_RoleUnassigned()
  {
    ApiKey apiKey = new(ApiKeyId.NewId(null), new FakePassword("hashed"), new DisplayName("CI"));
    Role role = new RoleBuilder().WithUniqueName("reader").Build();
    apiKey.Assign(role);
    ApiKeyDto dto = new() { Id = apiKey.EntityId };

    _apiKeyRepository.Setup(x => x.LoadAsync(apiKey.Id, _cancellationToken)).ReturnsAsync(apiKey);
    _roleManager.Setup(x => x.FindAsync("reader", "Role", _cancellationToken)).ReturnsAsync(role);
    _apiKeyQuerier.Setup(x => x.ReadAsync(apiKey, _cancellationToken)).ReturnsAsync(dto);

    ApiKeyDto result = await _unassignHandler.HandleAsync(new UnassignApiKeyRoleCommand(apiKey.EntityId, "reader"), _cancellationToken);

    Assert.Same(dto, result);
    Assert.False(apiKey.HasRole(role));
    _permissionService.Verify(x => x.CheckAsync(Actions.UnassignRole, apiKey, _cancellationToken), Times.Once);
    _apiKeyRepository.Verify(x => x.SaveAsync(apiKey, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "DeleteApiKey: it should delete the API key and return the DTO.")]
  public async Task Given_ApiKey_When_Delete_Then_Deleted()
  {
    ApiKey apiKey = new(ApiKeyId.NewId(null), new FakePassword("hashed"), new DisplayName("CI"));
    ApiKeyDto dto = new() { Id = apiKey.EntityId };
    _apiKeyRepository.Setup(x => x.LoadAsync(apiKey.Id, _cancellationToken)).ReturnsAsync(apiKey);
    _apiKeyQuerier.Setup(x => x.ReadAsync(apiKey, _cancellationToken)).ReturnsAsync(dto);

    ApiKeyDto result = await _deleteHandler.HandleAsync(new DeleteApiKeyCommand(apiKey.EntityId), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(apiKey.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, apiKey, _cancellationToken), Times.Once);
    _apiKeyRepository.Verify(x => x.SaveAsync(apiKey, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "DeleteApiKey: it should throw EntityNotFoundException when the API key is not found.")]
  public async Task Given_MissingApiKey_When_Delete_Then_EntityNotFoundException()
  {
    _apiKeyRepository.Setup(x => x.LoadAsync(It.IsAny<ApiKeyId>(), _cancellationToken)).ReturnsAsync((ApiKey?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _deleteHandler.HandleAsync(new DeleteApiKeyCommand(Guid.NewGuid()), _cancellationToken));
  }
}
