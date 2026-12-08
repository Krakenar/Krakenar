using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record RemoveUserIdentifierCommand(Guid Id, string Key) : ICommand<UserDto>;

public class RemoveUserIdentifierCommandHandler : ICommandHandler<RemoveUserIdentifierCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public RemoveUserIdentifierCommandHandler(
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

  public virtual async Task<UserDto> HandleAsync(RemoveUserIdentifierCommand command, CancellationToken cancellationToken)
  {
    Identifier key = new(command.Key);

    User user = await UserRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.RemoveIdentifier, user, cancellationToken);

    user.RemoveIdentifier(key, removedOn: null, ApplicationContext.Party);

    UserRepository.Update(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
