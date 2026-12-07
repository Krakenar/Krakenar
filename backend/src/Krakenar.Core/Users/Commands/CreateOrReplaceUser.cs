using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public record CreateOrReplaceUserCommand(CreateOrReplaceUserPayload Payload, Guid? Id) : ICommand<CreateOrReplaceUserResult>;

public class CreateOrReplaceUserCommandHandler : ICommandHandler<CreateOrReplaceUserCommand, CreateOrReplaceUserResult>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IUserManager UserManager { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public CreateOrReplaceUserCommandHandler(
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

  public virtual async Task<CreateOrReplaceUserResult> HandleAsync(CreateOrReplaceUserCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceUserPayload payload = command.Payload;
    new CreateOrReplaceUserValidator(ApplicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    User? user = command.Id.HasValue
      ? await UserRepository.LoadAsync(command.Id.Value, cancellationToken)
      : null;

    bool created = false;
    if (user is null)
    {
      await PermissionService.CheckAsync(Actions.CreateUser, cancellationToken);

      user = new User(payload.UniqueName, ApplicationContext.Realm, command.Id, createdOn: null, ApplicationContext.Party);
      created = true;
    }
    else
    {
      await PermissionService.CheckAsync(Actions.Update, user, cancellationToken);

      user.SetUniqueName(payload.UniqueName, changedOn: null, ApplicationContext.Party);
    }

    user.Update(
      new Optional<AddressPayload>(payload.Address),
      new Optional<EmailPayload>(payload.Email),
      new Optional<PhonePayload>(payload.Phone),
      new Optional<string>(payload.FirstName),
      new Optional<string>(payload.MiddleName),
      new Optional<string>(payload.LastName),
      new Optional<string>(payload.Nickname),
      new Optional<DateTime?>(payload.Birthdate),
      new Optional<string>(payload.Gender),
      new Optional<string>(payload.Locale),
      new Optional<string>(payload.TimeZone),
      new Optional<string>(payload.Picture),
      new Optional<string>(payload.Profile),
      new Optional<string>(payload.Website),
      payload.CustomAttributes,
      updatedOn: null,
      ApplicationContext.Party);

    await UserManager.EnsureUniqueAsync(user, cancellationToken);

    if (created)
    {
      UserRepository.Add(user);
    }
    else
    {
      UserRepository.Update(user);
    }

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    UserDto dto = await UserQuerier.ReadAsync(user, cancellationToken);
    return new CreateOrReplaceUserResult(dto, created);
  }
}
