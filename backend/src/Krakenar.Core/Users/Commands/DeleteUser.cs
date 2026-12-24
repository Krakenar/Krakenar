using Krakenar.Contracts.Users;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions;

namespace Krakenar.Core.Users.Commands;

public sealed record DeleteUserCommand(Guid Id) : ICommand<UserDto>;

internal sealed class DeleteUserCommandHandler : ICommandHandler<DeleteUserCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IOneTimePasswordRepository _oneTimePasswordRepository;
  private readonly IPermissionService _permissionService;
  private readonly ISessionRepository _sessionRepository;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public DeleteUserCommandHandler(
    IApplicationContext applicationContext,
    IOneTimePasswordRepository oneTimePasswordRepository,
    IPermissionService permissionService,
    ISessionRepository sessionRepository,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _oneTimePasswordRepository = oneTimePasswordRepository;
    _permissionService = permissionService;
    _sessionRepository = sessionRepository;
    _userQuerier = userQuerier;
    _userRepository = userRepository;
  }

  public async Task<UserDto> HandleAsync(DeleteUserCommand command, CancellationToken cancellationToken)
  {
    UserId userId = new(_applicationContext.RealmId, command.Id);
    User user = await _userRepository.LoadAsync(userId, cancellationToken)
      ?? throw new EntityNotFoundException(userId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, user, cancellationToken);

    UserDto dto = await _userQuerier.ReadAsync(user, cancellationToken);

    IReadOnlyCollection<OneTimePassword> oneTimePasswords = await _oneTimePasswordRepository.LoadAsync(user.Id, cancellationToken);
    foreach (OneTimePassword oneTimePassword in oneTimePasswords)
    {
      oneTimePassword.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    }
    await _oneTimePasswordRepository.SaveAsync(oneTimePasswords, cancellationToken);

    IReadOnlyCollection<Session> sessions = await _sessionRepository.LoadAsync(user.Id, isActive: null, cancellationToken);
    foreach (Session session in sessions)
    {
      session.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    }
    await _sessionRepository.SaveAsync(sessions, cancellationToken);

    user.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _userRepository.SaveAsync(user, cancellationToken);

    return dto;
  }
}
