using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords.Validators;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users;

namespace Krakenar.Core.Passwords.Commands;

public sealed record CreateOneTimePasswordCommand(CreateOneTimePasswordPayload Payload) : ICommand<OneTimePasswordDto>;

internal sealed class CreateOneTimePasswordCommandHandler : ICommandHandler<CreateOneTimePasswordCommand, OneTimePasswordDto>
{
  private const int DefaultLength = 6;

  private readonly IApplicationContext _applicationContext;
  private readonly IOneTimePasswordQuerier _oneTimePasswordQuerier;
  private readonly IOneTimePasswordRepository _oneTimePasswordRepository;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;
  private readonly IUserManager _userManager;

  public CreateOneTimePasswordCommandHandler(
    IApplicationContext applicationContext,
    IOneTimePasswordQuerier oneTimePasswordQuerier,
    IOneTimePasswordRepository oneTimePasswordRepository,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    IUserManager userManager)
  {
    _applicationContext = applicationContext;
    _oneTimePasswordQuerier = oneTimePasswordQuerier;
    _oneTimePasswordRepository = oneTimePasswordRepository;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
    _userManager = userManager;
  }

  public async Task<OneTimePasswordDto> HandleAsync(CreateOneTimePasswordCommand command, CancellationToken cancellationToken)
  {
    CreateOneTimePasswordPayload payload = command.Payload;
    new CreateOneTimePasswordValidator().ValidateAndThrow(payload);

    await _permissionService.CheckAsync(Actions.CreateOneTimePassword, cancellationToken);

    User? user = null;
    if (!string.IsNullOrWhiteSpace(payload.User))
    {
      user = await _userManager.ResolveAsync(payload.User, cancellationToken)
        ?? throw new EntityNotFoundException(_applicationContext.RealmId, User.EntityType, payload.User, nameof(payload.User));
    }

    OneTimePasswordId id = payload.Id.HasValue ? new(_applicationContext.RealmId, payload.Id.Value) : OneTimePasswordId.NewId(_applicationContext.RealmId);
    int length = payload.Length ?? DefaultLength;
    Password password = string.IsNullOrWhiteSpace(payload.Characters)
      ? _passwordManager.Generate(length, out string passwordString)
      : _passwordManager.Generate(payload.Characters, length, out passwordString);
    OneTimePassword oneTimePassword = new(
      id,
      password,
      user,
      payload.ExpiresOn,
      payload.MaximumAttempts,
      CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _oneTimePasswordRepository.SaveAsync(oneTimePassword, cancellationToken);

    OneTimePasswordDto dto = await _oneTimePasswordQuerier.ReadAsync(oneTimePassword, cancellationToken);
    dto.Password = passwordString;
    return dto;
  }
}
