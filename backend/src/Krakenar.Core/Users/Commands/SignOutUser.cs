using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record SignOutUserCommand(Guid Id) : ICommand<UserDto>;

public class SignOutUserCommandHandler : ICommandHandler<SignOutUserCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual ISessionRepository SessionRepository { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public SignOutUserCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ISessionRepository sessionRepository,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    SessionRepository = sessionRepository;
    UserQuerier = userQuerier;
    UserRepository = userRepository;
  }

  public virtual async Task<UserDto> HandleAsync(SignOutUserCommand command, CancellationToken cancellationToken)
  {
    User user = await UserRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.SignOut, user, cancellationToken);

    IReadOnlyCollection<Session> sessions = await SessionRepository.LoadActiveAsync(user.Id, cancellationToken);
    if (sessions.Count > 0)
    {
      DateTime signedOutOn = DateTime.Now;

      foreach (Session session in sessions)
      {
        session.SignOut(signedOutOn, ApplicationContext.Party);

        SessionRepository.Update(session);
      }

      await ApplicationContext.SaveChangesAsync(cancellationToken);
    }

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
