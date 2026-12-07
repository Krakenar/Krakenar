using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Validation;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record SaveUserIdentifierCommand(Guid Id, string Key, SaveUserIdentifierPayload Payload) : ICommand<UserDto>;

public class SaveUserIdentifierCommandHandler : ICommandHandler<SaveUserIdentifierCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IUserManager UserManager { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public SaveUserIdentifierCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IUserManager userManager,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    UserManager = userManager;
    UserQuerier = userQuerier;
    UserRepository = userRepository;
  }

  public virtual async Task<UserDto> HandleAsync(SaveUserIdentifierCommand command, CancellationToken cancellationToken)
  {
    CustomIdentifierDto identifier = new(command.Key, command.Payload.Value);
    new CustomIdentifierValidator().ValidateAndThrow(identifier);

    User user = await UserRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.SaveIdentifier, user, cancellationToken);

    user.SetIdentifier(identifier.Key, identifier.Value, changedOn: null, ApplicationContext.Party);

    await UserManager.EnsureUniqueAsync(user, cancellationToken);

    UserRepository.Update(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
