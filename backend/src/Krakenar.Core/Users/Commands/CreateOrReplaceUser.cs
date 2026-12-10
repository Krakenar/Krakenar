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

public sealed record CreateOrReplaceUserCommand(CreateOrReplaceUserPayload Payload, Guid? Id) : ICommand<CreateOrReplaceUserResult>;

internal sealed class CreateOrReplaceUserCommandHandler : ICommandHandler<CreateOrReplaceUserCommand, CreateOrReplaceUserResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IUserManager _userManager;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public CreateOrReplaceUserCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IUserManager userManager,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _userManager = userManager;
    _userQuerier = userQuerier;
    _userRepository = userRepository;
  }

  public async Task<CreateOrReplaceUserResult> HandleAsync(CreateOrReplaceUserCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceUserPayload payload = command.Payload;
    new CreateOrReplaceUserValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    UserId userId = UserId.NewId(_applicationContext.RealmId);
    User? user = null;
    if (command.Id.HasValue)
    {
      userId = new UserId(_applicationContext.RealmId, command.Id.Value);
      user = await _userRepository.LoadAsync(userId, cancellationToken);
    }

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);

    bool created = false;
    if (user is null)
    {
      await _permissionService.CheckAsync(Actions.CreateUser, cancellationToken);

      user = new User(userId, uniqueName, password: null, _applicationContext.Timestamp, _applicationContext.ActingParty);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, user, cancellationToken);

      user.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.ActingParty);
    }

    user.SetAddress(Address.TryCreate(payload.Address), _applicationContext.Timestamp, _applicationContext.ActingParty);
    user.SetEmail(Email.TryCreate(payload.Email), _applicationContext.Timestamp, _applicationContext.ActingParty);
    user.SetPhone(Phone.TryCreate(payload.Phone), _applicationContext.Timestamp, _applicationContext.ActingParty);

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
      CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.ActingParty);

    await _userManager.SaveAsync(user, cancellationToken);

    UserDto dto = await _userQuerier.ReadAsync(user, cancellationToken);
    return new CreateOrReplaceUserResult(dto, created);
  }
}
