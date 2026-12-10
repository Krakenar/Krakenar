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
    UserId userId = new(_applicationContext.RealmId, command.Id);
    User user = await _userRepository.LoadAsync(userId, cancellationToken)
      ?? throw new EntityNotFoundException(userId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.AssignRole, user, cancellationToken);

    Role role = await _roleManager.FindAsync(command.Role, nameof(command.Role), cancellationToken);
    user.Assign(role, _applicationContext.Timestamp, _applicationContext.ActingParty);

    await _userRepository.SaveAsync(user, cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
