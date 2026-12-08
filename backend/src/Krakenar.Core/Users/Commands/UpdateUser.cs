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

public sealed record UpdateUserCommand(Guid Id, UpdateUserPayload Payload) : ICommand<UserDto>;

internal sealed class UpdateUserCommandHandler : ICommandHandler<UpdateUserCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IUserManager _userManager;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public UpdateUserCommandHandler(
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

  public async Task<UserDto> HandleAsync(UpdateUserCommand command, CancellationToken cancellationToken)
  {
    UpdateUserPayload payload = command.Payload;
    new UpdateUserValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, user, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
      user.SetUniqueName(uniqueName, changedOn: null, _applicationContext.Party);
    }
    if (payload.Address is not null)
    {
      user.SetAddress(Address.TryCreate(payload.Address.Value), changedOn: null, _applicationContext.Party);
    }
    if (payload.Email is not null)
    {
      user.SetEmail(Email.TryCreate(payload.Email.Value), changedOn: null, _applicationContext.Party);
    }
    if (payload.Phone is not null)
    {
      user.SetPhone(Phone.TryCreate(payload.Phone.Value), changedOn: null, _applicationContext.Party);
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
      _applicationContext.Party);

    await _userManager.EnsureUniqueAsync(user, cancellationToken);

    _userRepository.Update(user);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
