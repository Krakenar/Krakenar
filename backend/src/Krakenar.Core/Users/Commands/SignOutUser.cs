using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record SignOutUserCommand(Guid Id) : ICommand<UserDto>;

internal sealed class SignOutUserCommandHandler : ICommandHandler<SignOutUserCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ISessionRepository _sessionRepository;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public SignOutUserCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ISessionRepository sessionRepository,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _sessionRepository = sessionRepository;
    _userQuerier = userQuerier;
    _userRepository = userRepository;
  }

  public async Task<UserDto> HandleAsync(SignOutUserCommand command, CancellationToken cancellationToken)
  {
    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.SignOut, user, cancellationToken);

    IReadOnlyCollection<Session> sessions = await _sessionRepository.LoadActiveAsync(user.Id, cancellationToken);
    if (sessions.Count > 0)
    {
      DateTime signedOutOn = DateTime.Now;

      foreach (Session session in sessions)
      {
        session.SignOut(signedOutOn, _applicationContext.Party);

        _sessionRepository.Update(session);
      }

      await _applicationContext.SaveChangesAsync(cancellationToken);
    }

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
