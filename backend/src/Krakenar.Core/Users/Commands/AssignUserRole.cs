using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Roles;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record AssignUserRoleCommand(Guid Id, string Role) : ICommand<UserDto>;

internal sealed class AssignUserRoleCommandHandler : ICommandHandler<AssignUserRoleCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRoleManager _roleManager;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public AssignUserRoleCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleManager roleManager,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _roleManager = roleManager;
    _userQuerier = userQuerier;
    _userRepository = userRepository;
  }

  public async Task<UserDto> HandleAsync(AssignUserRoleCommand command, CancellationToken cancellationToken)
  {
    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.AssignRole, user, cancellationToken);

    Role role = await _roleManager.FindAsync(command.Role, nameof(command.Role), cancellationToken);
    user.Assign(role, assignedOn: null, _applicationContext.Party);

    _userRepository.Update(user);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
