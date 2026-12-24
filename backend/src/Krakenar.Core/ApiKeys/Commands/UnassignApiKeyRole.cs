using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Roles;

namespace Krakenar.Core.ApiKeys.Commands;

public sealed record UnassignApiKeyRoleCommand(Guid Id, string Role) : ICommand<ApiKeyDto>;

internal sealed class UnassignApiKeyRoleCommandHandler : ICommandHandler<UnassignApiKeyRoleCommand, ApiKeyDto>
{
  private readonly IApiKeyQuerier _apiKeyQuerier;
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRoleManager _roleManager;

  public UnassignApiKeyRoleCommandHandler(
    IApiKeyQuerier apiKeyQuerier,
    IApiKeyRepository apiKeyRepository,
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleManager roleManager)
  {
    _apiKeyQuerier = apiKeyQuerier;
    _apiKeyRepository = apiKeyRepository;
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _roleManager = roleManager;
  }

  public async Task<ApiKeyDto> HandleAsync(UnassignApiKeyRoleCommand command, CancellationToken cancellationToken)
  {
    ApiKeyId apiKeyId = new(_applicationContext.RealmId, command.Id);
    ApiKey apiKey = await _apiKeyRepository.LoadAsync(apiKeyId, cancellationToken)
      ?? throw new EntityNotFoundException(apiKeyId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.UnassignRole, apiKey, cancellationToken);

    Role role = await _roleManager.FindAsync(command.Role, nameof(command.Role), cancellationToken);
    apiKey.Unassign(role, _applicationContext.Timestamp, _applicationContext.Party);

    await _apiKeyRepository.SaveAsync(apiKey, cancellationToken);

    return await _apiKeyQuerier.ReadAsync(apiKey, cancellationToken);
  }
}
