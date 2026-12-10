using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record EnableUserCommand(Guid Id) : ICommand<UserDto>;

internal sealed class EnableUserCommandHandler : ICommandHandler<EnableUserCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public EnableUserCommandHandler(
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

  public async Task<UserDto> HandleAsync(EnableUserCommand command, CancellationToken cancellationToken)
  {
    UserId userId = new(_applicationContext.RealmId, command.Id);
    User user = await _userRepository.LoadAsync(userId, cancellationToken)
      ?? throw new EntityNotFoundException(userId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Enable, user, cancellationToken);

    user.Enable(_applicationContext.Timestamp, _applicationContext.ActingParty);

    await _userRepository.SaveAsync(user, cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
