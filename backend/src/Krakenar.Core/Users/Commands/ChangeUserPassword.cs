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

    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.ChangePassword, user, cancellationToken);

    #region TODO(fpion): refactor
    //if (!string.IsNullOrWhiteSpace(payload.Current))
    //{
    //  if (user.PasswordHash is null)
    //  {
    //    throw new UserHasNoPasswordException(_applicationContext.Realm?.Id, user.Id);
    //  }

    //  Password current = _passwordManager.Decode(user.PasswordHash);
    //  if (!current.IsMatch(payload.Current))
    //  {
    //    throw new IncorrectUserPasswordException(_applicationContext.Realm?.Id, user.Id, payload.Current);
    //  }
    //}
    #endregion

    Password password = _passwordManager.ValidateAndHash(payload.Password);

    user.ChangePassword(password, changedOn: null, _applicationContext.Party);

    _userRepository.Update(user);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
