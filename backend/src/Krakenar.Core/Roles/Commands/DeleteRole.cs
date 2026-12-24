using Krakenar.Contracts.Roles;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users;

namespace Krakenar.Core.Roles.Commands;

public sealed record DeleteRoleCommand(Guid Id) : ICommand<RoleDto>;

internal sealed class DeleteRoleCommandHandler : ICommandHandler<DeleteRoleCommand, RoleDto>
{
  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRoleQuerier _roleQuerier;
  private readonly IRoleRepository _roleRepository;
  private readonly IUserRepository _userRepository;

  public DeleteRoleCommandHandler(
    IApiKeyRepository apiKeyRepository,
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleQuerier roleQuerier,
    IRoleRepository roleRepository,
    IUserRepository userRepository)
  {
    _apiKeyRepository = apiKeyRepository;
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _roleQuerier = roleQuerier;
    _roleRepository = roleRepository;
    _userRepository = userRepository;
  }

  public async Task<RoleDto> HandleAsync(DeleteRoleCommand command, CancellationToken cancellationToken)
  {
    RoleId roleId = new(_applicationContext.RealmId, command.Id);
    Role role = await _roleRepository.LoadAsync(roleId, cancellationToken)
      ?? throw new EntityNotFoundException(roleId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, role, cancellationToken);

    RoleDto dto = await _roleQuerier.ReadAsync(role, cancellationToken);

    IReadOnlyCollection<ApiKey> apiKeys = await _apiKeyRepository.LoadAsync(role.Id, cancellationToken);
    foreach (ApiKey apiKey in apiKeys)
    {
      apiKey.Unassign(role, _applicationContext.Timestamp, _applicationContext.Party);
    }
    await _apiKeyRepository.SaveAsync(apiKeys, cancellationToken);

    IReadOnlyCollection<User> users = await _userRepository.LoadAsync(role.Id, cancellationToken);
    foreach (User user in users)
    {
      user.Unassign(role, _applicationContext.Timestamp, _applicationContext.Party);
    }
    await _userRepository.SaveAsync(users, cancellationToken);

    role.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _roleRepository.SaveAsync(role, cancellationToken);

    return dto;
  }
}
