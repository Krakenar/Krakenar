using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record ChangeUserPasswordCommand(Guid Id, ChangeUserPasswordPayload Payload) : ICommand<UserDto>;

internal sealed class ChangeUserPasswordCommandHandler : ICommandHandler<ChangeUserPasswordCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public ChangeUserPasswordCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
    _userQuerier = userQuerier;
    _userRepository = userRepository;
  }

  public async Task<UserDto> HandleAsync(ChangeUserPasswordCommand command, CancellationToken cancellationToken)
  {
    ChangeUserPasswordPayload payload = command.Payload;
    new ChangeUserPasswordValidator(_applicationContext.PasswordSettings).ValidateAndThrow(payload);

    UserId userId = new(_applicationContext.RealmId, command.Id);
    User user = await _userRepository.LoadAsync(userId, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.ChangePassword, user, cancellationToken);

    #region TODO(fpion): refactor
    if (user.PasswordHash is null)
    {
      throw new UserHasNoPasswordException(user);
    }
    if (!_passwordManager.Verify(payload.Password, user.PasswordHash))
    {
      throw new IncorrectUserPasswordException(user);
    }
    #endregion

    Password password = _passwordManager.ValidateAndHash(payload.Password);

    user.ChangePassword(password, _applicationContext.Timestamp, _applicationContext.ActingParty);

    await _userRepository.SaveAsync(user, cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
