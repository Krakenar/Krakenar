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
      UniqueName uniqueName = new(ApplicationContext.UniqueNameSettings, payload.UniqueName);
      user.SetUniqueName(uniqueName, changedOn: null, ApplicationContext.Party);
    }
    if (payload.Address is not null)
    {
      user.SetAddress(Address.TryCreate(payload.Address.Value), changedOn: null, ApplicationContext.Party);
    }
    if (payload.Email is not null)
    {
      user.SetEmail(Email.TryCreate(payload.Email.Value), changedOn: null, ApplicationContext.Party);
    }
    if (payload.Phone is not null)
    {
      user.SetPhone(Phone.TryCreate(payload.Phone.Value), changedOn: null, ApplicationContext.Party);
    }
    user.Update(
      payload.FirstName is null ? null : new Optional<PersonName>(PersonName.TryCreate(payload.FirstName.Value)),
      payload.MiddleName is null ? null : new Optional<PersonName>(PersonName.TryCreate(payload.MiddleName.Value)),
      payload.LastName is null ? null : new Optional<PersonName>(PersonName.TryCreate(payload.LastName.Value)),
      payload.Nickname is null ? null : new Optional<PersonName>(PersonName.TryCreate(payload.Nickname.Value)),
      payload.Birthdate is null ? null : new Optional<Birthdate>(Birthdate.TryCreate(payload.Birthdate.Value)),
      payload.Gender is null ? null : new Optional<Gender>(Gender.TryCreate(payload.Gender.Value)),
      payload.Locale is null ? null : new Optional<Locale>(Locale.TryCreate(payload.Locale.Value)),
      payload.TimeZone is null ? null : new Optional<TimeZone>(TimeZone.TryCreate(payload.TimeZone.Value)),
      payload.Picture is null ? null : new Optional<Url>(Url.TryCreate(payload.Picture.Value)),
      payload.Profile is null ? null : new Optional<Url>(Url.TryCreate(payload.Profile.Value)),
      payload.Website is null ? null : new Optional<Url>(Url.TryCreate(payload.Website.Value)),
      payload.CustomAttributes?.ToValueObjects(),
      updatedOn: null,
      ApplicationContext.Party);

    await UserManager.EnsureUniqueAsync(user, cancellationToken);

    UserRepository.Update(user);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await UserQuerier.ReadAsync(user, cancellationToken);
  }
}
