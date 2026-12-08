using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record DeleteUserCommand(Guid Id) : ICommand<UserDto>;

internal sealed class DeleteUserCommandHandler : ICommandHandler<DeleteUserCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public DeleteUserCommandHandler(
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

  public async Task<UserDto> HandleAsync(DeleteUserCommand command, CancellationToken cancellationToken)
  {
    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, user, cancellationToken);

    UserDto dto = await _userQuerier.ReadAsync(user, cancellationToken);

    _userRepository.Remove(user);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return dto;
  }
}
