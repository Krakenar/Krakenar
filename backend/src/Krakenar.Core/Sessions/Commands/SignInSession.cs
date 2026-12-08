using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions.Validators;
using Krakenar.Core.Users;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Commands;

public sealed record SignInSessionCommand(SignInSessionPayload Payload) : ICommand<SessionDto>;

internal sealed class SignInSessionCommandHandler : ICommandHandler<SignInSessionCommand, SessionDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;
  private readonly ISessionQuerier _sessionQuerier;
  private readonly ISessionRepository _sessionRepository;
  private readonly IUserManager _userManager;
  private readonly IUserRepository _userRepository;

  public SignInSessionCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    ISessionQuerier sessionQuerier,
    ISessionRepository sessionRepository,
    IUserManager userManager,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
    _sessionQuerier = sessionQuerier;
    _sessionRepository = sessionRepository;
    _userManager = userManager;
    _userRepository = userRepository;
  }

  public async Task<SessionDto> HandleAsync(SignInSessionCommand command, CancellationToken cancellationToken)
  {
    SignInSessionPayload payload = command.Payload;
    new SignInSessionValidator().ValidateAndThrow(payload);

    User user = await _userManager.ResolveAsync(payload.Username, cancellationToken)
      ?? throw new UserNotFoundException(_applicationContext.Realm?.Id, payload.Username, nameof(payload.Username));
    await _permissionService.CheckAsync(Actions.SignIn, user, cancellationToken);

    await _userManager.AuthenticateAsync(user, payload.Password, cancellationToken);

    Password? secret = null;
    string? secretString = null;
    if (payload.IsPersistent)
    {
      secret = _passwordManager.GenerateBase64(RefreshToken.SecretLength, out secretString);
    }

    Session session = new(user, secret, payload.CustomAttributes.ToValueObjects(), id: null, user.AuthenticatedOn, _applicationContext.Party);

    _userRepository.Update(user);
    _sessionRepository.Add(session);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    SessionDto dto = await _sessionQuerier.ReadAsync(session, cancellationToken);
    if (secretString is not null)
    {
      dto.RefreshToken = new RefreshToken(session.Id, secretString).ToString();
    }
    return dto;
  }
}
