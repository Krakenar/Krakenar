using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Commands;

public sealed record RenewSessionCommand(RenewSessionPayload Payload) : ICommand<SessionDto>;

internal sealed class RenewSessionCommandHandler : ICommandHandler<RenewSessionCommand, SessionDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPasswordManager _passwordManager;
  private readonly IPermissionService _permissionService;
  private readonly ISessionQuerier _sessionQuerier;
  private readonly ISessionRepository _sessionRepository;

  public RenewSessionCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    ISessionQuerier sessionQuerier,
    ISessionRepository sessionRepository)
  {
    _applicationContext = applicationContext;
    _passwordManager = passwordManager;
    _permissionService = permissionService;
    _sessionQuerier = sessionQuerier;
    _sessionRepository = sessionRepository;
  }

  public async Task<SessionDto> HandleAsync(RenewSessionCommand command, CancellationToken cancellationToken)
  {
    RenewSessionPayload payload = command.Payload;
    new RenewSessionValidator().ValidateAndThrow(payload);

    RefreshToken refreshToken;
    try
    {
      refreshToken = RefreshToken.Decode(payload.RefreshToken);
    }
    catch (Exception innerException)
    {
      throw new InvalidRefreshTokenException(innerException);
    }

    SessionId sessionId = new(_applicationContext.RealmId, refreshToken.SessionId);
    Session session = await _sessionRepository.LoadAsync(sessionId, cancellationToken)
      ?? throw new SessionNotFoundException(sessionId);
    await _permissionService.CheckAsync(Actions.Renew, session, cancellationToken);

    if (session.SecretHash is null)
    {
      throw new SessionIsNotPersistentException(session);
    }
    if (!_passwordManager.Verify(refreshToken.Secret, session.SecretHash))
    {
      throw new IncorrectSessionSecretException(session);
    }

    Password secret = _passwordManager.GenerateBase64(RefreshToken.SecretLength, out string secretString);
    session.Renew(secret, CustomAttributesHelper.ToDictionary(payload.CustomAttributes), _applicationContext.Timestamp, _applicationContext.ActingParty);

    await _sessionRepository.SaveAsync(session, cancellationToken);

    SessionDto dto = await _sessionQuerier.ReadAsync(session, cancellationToken);
    dto.RefreshToken = new RefreshToken(session.EntityId, secretString).ToString();
    return dto;
  }
}
