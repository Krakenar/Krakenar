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
    RoleId roleId = new(_applicationContext.RealmId, command.Id);
    Role role = await _roleRepository.LoadAsync(roleId, cancellationToken)
      ?? throw new EntityNotFoundException(roleId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, role, cancellationToken);

    RoleDto dto = await _roleQuerier.ReadAsync(role, cancellationToken);

    // TODO(fpion): unassign API keys
    // TODO(fpion): unassign users

    role.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _roleRepository.SaveAsync(role, cancellationToken);

    return dto;
  }
}
