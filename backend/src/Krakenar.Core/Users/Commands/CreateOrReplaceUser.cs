using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;
using TimeZone = Krakenar.Core.Localization.TimeZone;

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
    UniqueName uniqueName = new(ApplicationContext.UniqueNameSettings, payload.UniqueName);

    bool created = false;
    if (user is null)
    {
      await PermissionService.CheckAsync(Actions.CreateUser, cancellationToken);

      user = new User(uniqueName, ApplicationContext.Realm, command.Id, createdOn: null, ApplicationContext.Party);
      created = true;
    }
    else
    {
      await PermissionService.CheckAsync(Actions.Update, user, cancellationToken);

      user.SetUniqueName(uniqueName, changedOn: null, ApplicationContext.Party);
    }

    user.SetAddress(Address.TryCreate(payload.Address), changedOn: null, ApplicationContext.Party);
    user.SetEmail(Email.TryCreate(payload.Email), changedOn: null, ApplicationContext.Party);
    user.SetPhone(Phone.TryCreate(payload.Phone), changedOn: null, ApplicationContext.Party);

    user.Update(
      new Optional<PersonName>(PersonName.TryCreate(payload.FirstName)),
      new Optional<PersonName>(PersonName.TryCreate(payload.MiddleName)),
      new Optional<PersonName>(PersonName.TryCreate(payload.LastName)),
      new Optional<PersonName>(PersonName.TryCreate(payload.Nickname)),
      new Optional<Birthdate>(Birthdate.TryCreate(payload.Birthdate)),
      new Optional<Gender>(Gender.TryCreate(payload.Gender)),
      new Optional<Locale>(Locale.TryCreate(payload.Locale)),
      new Optional<TimeZone>(TimeZone.TryCreate(payload.TimeZone)),
      new Optional<Url>(Url.TryCreate(payload.Picture)),
      new Optional<Url>(Url.TryCreate(payload.Profile)),
      new Optional<Url>(Url.TryCreate(payload.Website)),
      payload.CustomAttributes.ToValueObjects(),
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
