using Krakenar.Contracts.Users;
using Krakenar.Core.Permissions;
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
    CustomIdentifier identifier = new(new Identifier(command.Key), command.Payload.Value);

    User user = await _userRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, User.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.SaveIdentifier, user, cancellationToken);

    user.SetIdentifier(identifier, changedOn: null, _applicationContext.Party);

    await _userManager.EnsureUniqueAsync(user, cancellationToken);

    _userRepository.Update(user);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _userQuerier.ReadAsync(user, cancellationToken);
  }
}
