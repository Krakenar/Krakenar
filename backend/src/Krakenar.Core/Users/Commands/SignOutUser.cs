using Krakenar.Contracts.Users;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions;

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
    UserId userId = new(_applicationContext.RealmId, command.Id);
    User user = await _userRepository.LoadAsync(userId, cancellationToken)
      ?? throw new EntityNotFoundException(userId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.SignOut, user, cancellationToken);

    IReadOnlyCollection<Session> sessions = await _sessionRepository.LoadAsync(user.Id, isActive: true, cancellationToken);
    foreach (Session session in sessions)
    {
      session.SignOut(_applicationContext.Timestamp, _applicationContext.Party);
    }
    await _sessionRepository.SaveAsync(sessions, cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
