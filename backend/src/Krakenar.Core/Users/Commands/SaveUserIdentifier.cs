using FluentValidation;
using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Users.Commands;

public sealed record SaveUserIdentifierCommand(Guid Id, string Key, SaveUserIdentifierPayload Payload) : ICommand<UserDto>;

internal sealed class SaveUserIdentifierCommandHandler : ICommandHandler<SaveUserIdentifierCommand, UserDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IUserManager _userManager;
  private readonly IUserQuerier _userQuerier;
  private readonly IUserRepository _userRepository;

  public SaveUserIdentifierCommandHandler(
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

  public async Task<UserDto> HandleAsync(SaveUserIdentifierCommand command, CancellationToken cancellationToken)
  {
    Identifier identifier = new(command.Key);

    SaveUserIdentifierPayload payload = command.Payload;
    new SaveUserIdentifierValidator().ValidateAndThrow(payload);

    UserId userId = new(_applicationContext.RealmId, command.Id);
    User user = await _userRepository.LoadAsync(userId, cancellationToken)
      ?? throw new EntityNotFoundException(userId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.SaveIdentifier, user, cancellationToken);

    CustomIdentifierValue value = new(payload.Value);
    user.SetIdentifier(identifier, value, _applicationContext.Timestamp, _applicationContext.ActingParty);

    await _userManager.SaveAsync(user, cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
