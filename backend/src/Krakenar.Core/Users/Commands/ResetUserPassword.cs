using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record ResetUserPasswordCommand(Guid Id, ResetUserPasswordPayload Payload) : ICommand<UserDto>;

internal sealed class ResetUserPasswordCommandHandler : ICommandHandler<ResetUserPasswordCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public ResetUserPasswordCommandHandler(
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

  public async Task<UserDto> HandleAsync(ResetUserPasswordCommand command, CancellationToken cancellationToken)
  {
    ResetUserPasswordPayload payload = command.Payload;
    new ResetUserPasswordValidator(_applicationContext.PasswordSettings).ValidateAndThrow(payload);

    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.ResetPassword, user, cancellationToken);

    Password password = _passwordManager.ValidateAndHash(payload.Password);

    user.ResetPassword(password, resetOn: null, _applicationContext.Party);

    _userRepository.Update(user);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
