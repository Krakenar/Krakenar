using FluentValidation;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords.Validators;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Passwords.Commands;

public sealed record ValidateOneTimePasswordCommand(Guid Id, ValidateOneTimePasswordPayload Payload) : ICommand<OneTimePasswordDto>;

internal sealed class ValidateOneTimePasswordCommandHandler : ICommandHandler<ValidateOneTimePasswordCommand, OneTimePasswordDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IOneTimePasswordQuerier _oneTimePasswordQuerier;
  private readonly IOneTimePasswordRepository _oneTimePasswordRepository;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;

  public ValidateOneTimePasswordCommandHandler(
    IApplicationContext applicationContext,
    IOneTimePasswordQuerier oneTimePasswordQuerier,
    IOneTimePasswordRepository oneTimePasswordRepository,
    IPasswordManager passwordManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _oneTimePasswordQuerier = oneTimePasswordQuerier;
    _oneTimePasswordRepository = oneTimePasswordRepository;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
  }

  public async Task<OneTimePasswordDto> HandleAsync(ValidateOneTimePasswordCommand command, CancellationToken cancellationToken)
  {
    ValidateOneTimePasswordPayload payload = command.Payload;
    new ValidateOneTimePasswordValidator().ValidateAndThrow(payload);

    OneTimePasswordId id = new(_applicationContext.RealmId, command.Id);
    OneTimePassword oneTimePassword = await _oneTimePasswordRepository.LoadAsync(id, cancellationToken)
      ?? throw new EntityNotFoundException(id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Validate, oneTimePassword, cancellationToken);

    if (!_passwordManager.Verify(payload.Password, oneTimePassword.PasswordHash))
    {
      oneTimePassword.Fail(_applicationContext.Timestamp, _applicationContext.Party);
      await _oneTimePasswordRepository.SaveAsync(oneTimePassword, cancellationToken);

      throw new IncorrectOneTimePasswordException(oneTimePassword);
    }

    oneTimePassword.Succeed(CustomAttributesHelper.ToDictionary(payload.CustomAttributes), _applicationContext.Timestamp, _applicationContext.Party);
    await _oneTimePasswordRepository.SaveAsync(oneTimePassword, cancellationToken);

    return await _oneTimePasswordQuerier.ReadAsync(oneTimePassword, cancellationToken);
  }
}
