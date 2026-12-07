using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Commands;

public record DeleteRoleCommand(Guid Id) : ICommand<RoleDto>;

public class DeleteRoleCommandHandler : ICommandHandler<DeleteRoleCommand, RoleDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IRoleQuerier RoleQuerier { get; }
  protected virtual IRoleRepository RoleRepository { get; }

  public DeleteRoleCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleQuerier roleQuerier,
    IRoleRepository roleRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    RoleQuerier = roleQuerier;
    RoleRepository = roleRepository;
  }

  public virtual async Task<RoleDto> HandleAsync(DeleteRoleCommand command, CancellationToken cancellationToken)
  {
    Role role = await RoleRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, Role.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.Delete, role, cancellationToken);

    RoleDto dto = await RoleQuerier.ReadAsync(role, cancellationToken);

    RoleRepository.Remove(role);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return dto;
  }
}
