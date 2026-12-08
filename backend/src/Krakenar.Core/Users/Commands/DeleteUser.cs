using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record DeleteUserCommand(Guid Id) : ICommand<UserDto>;

public class DeleteUserCommandHandler : ICommandHandler<DeleteUserCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public DeleteUserCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    UserQuerier = userQuerier;
    UserRepository = userRepository;
  }

  public virtual async Task<UserDto> HandleAsync(DeleteUserCommand command, CancellationToken cancellationToken)
  {
    User user = await UserRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.Delete, user, cancellationToken);

    UserDto dto = await UserQuerier.ReadAsync(user, cancellationToken);

    UserRepository.Remove(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return dto;
  }
}
