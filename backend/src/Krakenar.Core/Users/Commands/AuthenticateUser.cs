using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record AuthenticateUserCommand(AuthenticateUserPayload Payload) : ICommand<UserDto>;

public class AuthenticateUserCommandHandler : ICommandHandler<AuthenticateUserCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPasswordManager PasswordManager { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IUserManager UserManager { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public AuthenticateUserCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    IUserManager userManager,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PasswordManager = passwordManager;
    PermissionService = permissionService;
    UserManager = userManager;
    UserQuerier = userQuerier;
    UserRepository = userRepository;
  }

  public async Task<UserDto> HandleAsync(AuthenticateUserCommand command, CancellationToken cancellationToken)
  {
    AuthenticateUserPayload payload = command.Payload;
    new AuthenticateUserValidator().ValidateAndThrow(payload);

    User user = await UserManager.ResolveAsync(payload.Username, cancellationToken)
      ?? throw new UserNotFoundException(ApplicationContext.Realm?.Id, payload.Username, nameof(payload.Username));
    await PermissionService.CheckAsync(Actions.Authenticate, user, cancellationToken);

    await UserManager.AuthenticateAsync(user, payload.Password, cancellationToken);

    UserRepository.Update(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
