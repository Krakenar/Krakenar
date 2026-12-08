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
      throw new InvalidRefreshTokenException(payload.RefreshToken, nameof(payload.RefreshToken), innerException);
    }

    Session session = await _sessionRepository.LoadAsync(refreshToken.SessionId, cancellationToken)
      ?? throw new SessionNotFoundException(_applicationContext.Realm?.Id, refreshToken.SessionId, nameof(payload.RefreshToken));
    await _permissionService.CheckAsync(Actions.Renew, session, cancellationToken);

    if (session.SecretHash is null)
    {
      throw new SessionIsNotPersistentException(_applicationContext.Realm?.Id, session.Id);
    }

    Password oldSecret = _passwordManager.Decode(session.SecretHash);
    if (!oldSecret.IsMatch(refreshToken.Secret))
    {
      throw new IncorrectSessionSecretException(_applicationContext.Realm?.Id, session.Id, refreshToken.Secret);
    }

    Password newSecret = _passwordManager.GenerateBase64(RefreshToken.SecretLength, out string secretString);
    session.Renew(newSecret, payload.CustomAttributes.ToValueObjects(), renewedOn: null, _applicationContext.Party);

    _sessionRepository.Update(session);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    SessionDto dto = await _sessionQuerier.ReadAsync(session, cancellationToken);
    dto.RefreshToken = new RefreshToken(session.Id, secretString).ToString();
    return dto;
  }
}
