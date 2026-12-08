using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record DisableUserCommand(Guid Id) : ICommand<UserDto>;

internal sealed class DisableUserCommandHandler : ICommandHandler<DisableUserCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public DisableUserCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _userQuerier = userQuerier;
    _userRepository = userRepository;
  }

  public async Task<UserDto> HandleAsync(DisableUserCommand command, CancellationToken cancellationToken)
  {
    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Disable, user, cancellationToken);

    user.Disable(disabledOn: null, _applicationContext.Party);

    _userRepository.Update(user);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
