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

  public SignInSessionCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    ISessionQuerier sessionQuerier,
    ISessionRepository sessionRepository,
    IUserManager userManager)
  {
    _applicationContext = applicationContext;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
    _sessionQuerier = sessionQuerier;
    _sessionRepository = sessionRepository;
    _userManager = userManager;
  }

  public async Task<SessionDto> HandleAsync(SignInSessionCommand command, CancellationToken cancellationToken)
  {
    SignInSessionPayload payload = command.Payload;
    new SignInSessionValidator().ValidateAndThrow(payload);

    UserAggregate user = await _userManager.ResolveAsync(payload.Username, cancellationToken)
      ?? throw new UserNotFoundException(_applicationContext.RealmId, payload.Username, nameof(payload.Username));
    await _permissionService.CheckAsync(Actions.SignIn, user, cancellationToken);

    #region TODO(fpion): refactor
    if (user.PasswordHash is null)
    {
      throw new UserHasNoPasswordException(user);
    }
    if (!_passwordManager.Verify(payload.Password, user.PasswordHash))
    {
      throw new IncorrectUserPasswordException(user);
    }
    if (user.IsDisabled)
    {
      throw new UserIsDisabledException(user);
    }
    if (_applicationContext.RequireConfirmedAccount && !user.IsConfirmed)
    {
      throw new UserIsNotConfirmedException(user);
    }
    #endregion

    Password? secret = null;
    string? secretString = null;
    if (payload.IsPersistent)
    {
      secret = _passwordManager.GenerateBase64(RefreshToken.SecretLength, out secretString);
    }

    SessionId sessionId = SessionId.NewId(_applicationContext.RealmId);
    Session session = new(
      sessionId,
      user,
      secret,
      CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.ActingParty);

    await _sessionRepository.SaveAsync(session, cancellationToken); // TODO(fpion): user.AuthenticatedOn

    SessionDto dto = await _sessionQuerier.ReadAsync(session, cancellationToken);
    if (secretString is not null)
    {
      dto.RefreshToken = new RefreshToken(session.EntityId, secretString).ToString();
    }
    return dto;
  }
}
