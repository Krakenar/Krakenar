using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Commands;

public sealed record DeleteRoleCommand(Guid Id) : ICommand<RoleDto>;

internal sealed class DeleteRoleCommandHandler : ICommandHandler<DeleteRoleCommand, RoleDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRoleQuerier _roleQuerier;
  private readonly IRoleRepository _roleRepository;

  public DeleteRoleCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleQuerier roleQuerier,
    IRoleRepository roleRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _roleQuerier = roleQuerier;
    _roleRepository = roleRepository;
  }

  public async Task<RoleDto> HandleAsync(DeleteRoleCommand command, CancellationToken cancellationToken)
  {
    Role role = await _roleRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, Role.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, role, cancellationToken);

    RoleDto dto = await _roleQuerier.ReadAsync(role, cancellationToken);

    _roleRepository.Remove(role);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return dto;
  }
}
