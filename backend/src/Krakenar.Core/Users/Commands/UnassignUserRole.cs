using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Roles;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record UnassignUserRoleCommand(Guid Id, string Role) : ICommand<UserDto>;

public class UnassignUserRoleCommandHandler : ICommandHandler<UnassignUserRoleCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IRoleManager RoleManager { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public UnassignUserRoleCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleManager roleManager,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    RoleManager = roleManager;
    UserQuerier = userQuerier;
    UserRepository = userRepository;
  }

  public virtual async Task<UserDto> HandleAsync(UnassignUserRoleCommand command, CancellationToken cancellationToken)
  {
    User user = await UserRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.UnassignRole, user, cancellationToken);

    Role role = await RoleManager.FindAsync(command.Role, nameof(command.Role), cancellationToken);
    user.Unassign(role, unassignedOn: null, ApplicationContext.Party);

    UserRepository.Update(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
