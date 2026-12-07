using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record UpdateUserCommand(Guid Id, UpdateUserPayload Payload) : ICommand<UserDto>;

public class UpdateUserCommandHandler : ICommandHandler<UpdateUserCommand, UserDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IUserManager UserManager { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public UpdateUserCommandHandler(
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

  public virtual async Task<UserDto> HandleAsync(UpdateUserCommand command, CancellationToken cancellationToken)
  {
    UpdateUserPayload payload = command.Payload;
    new UpdateUserValidator(ApplicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    User user = await UserRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.Update, user, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      user.SetUniqueName(payload.UniqueName, changedOn: null, ApplicationContext.Party);
    }
    // TODO(fpion): Address
    // TODO(fpion): Email
    // TODO(fpion): Phone
    user.Update(
      payload.FirstName,
      payload.MiddleName,
      payload.LastName,
      payload.Nickname,
      payload.Birthdate,
      payload.Gender,
      payload.Locale,
      payload.TimeZone,
      payload.Picture,
      payload.Profile,
      payload.Website,
      payload.CustomAttributes,
      updatedOn: null,
      ApplicationContext.Party);

    await UserManager.EnsureUniqueAsync(user, cancellationToken);

    UserRepository.Update(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
