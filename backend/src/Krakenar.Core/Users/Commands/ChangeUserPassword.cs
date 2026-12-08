using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record ChangeUserPasswordCommand(Guid Id, ChangeUserPasswordPayload Payload) : ICommand<UserDto>;

public class ChangeUserPasswordCommandHandler : ICommandHandler<ChangeUserPasswordCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPasswordManager PasswordManager { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public ChangeUserPasswordCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PasswordManager = passwordManager;
    PermissionService = permissionService;
    UserQuerier = userQuerier;
    UserRepository = userRepository;
  }

  public virtual async Task<UserDto> HandleAsync(ChangeUserPasswordCommand command, CancellationToken cancellationToken)
  {
    ChangeUserPasswordPayload payload = command.Payload;
    new ChangeUserPasswordValidator(ApplicationContext.PasswordSettings).ValidateAndThrow(payload);

    User user = await UserRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.ChangePassword, user, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.Current))
    {
      if (user.PasswordHash is null)
      {
        throw new UserHasNoPasswordException(ApplicationContext.Realm?.Id, user.Id);
      }

      Password current = PasswordManager.Decode(user.PasswordHash);
      if (!current.IsMatch(payload.Current))
      {
        throw new IncorrectUserPasswordException(ApplicationContext.Realm?.Id, user.Id, payload.Current);
      }
    }

    Password password = PasswordManager.ValidateAndHash(payload.Password);

    user.ChangePassword(password, changedOn: null, ApplicationContext.Party);

    UserRepository.Update(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
