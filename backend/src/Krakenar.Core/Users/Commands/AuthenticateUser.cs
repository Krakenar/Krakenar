using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record AuthenticateUserCommand(AuthenticateUserPayload Payload) : ICommand<UserDto>;

internal sealed class AuthenticateUserCommandHandler : ICommandHandler<AuthenticateUserCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;
  private readonly IUserManager _userManager;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public AuthenticateUserCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    IUserManager userManager,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
    _userManager = userManager;
    _userQuerier = userQuerier;
    _userRepository = userRepository;
  }

  public async Task<UserDto> HandleAsync(AuthenticateUserCommand command, CancellationToken cancellationToken)
  {
    AuthenticateUserPayload payload = command.Payload;
    new AuthenticateUserValidator().ValidateAndThrow(payload);

    UserAggregate user = await _userManager.ResolveAsync(payload.Username, cancellationToken)
      ?? throw new UserNotFoundException(_applicationContext.RealmId, payload.Username, nameof(payload.Username));
    await _permissionService.CheckAsync(Actions.Authenticate, user, cancellationToken);

    //await _userManager.AuthenticateAsync(user, payload.Password, cancellationToken);

    await _userRepository.SaveAsync(user, cancellationToken); // TODO(fpion): nothing to update!

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
