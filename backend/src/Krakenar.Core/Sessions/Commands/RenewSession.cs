using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Commands;

public record RenewSessionCommand(RenewSessionPayload Payload) : ICommand<SessionDto>;

public class RenewSessionCommandHandler : ICommandHandler<RenewSessionCommand, SessionDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPasswordManager PasswordManager { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual ISessionQuerier SessionQuerier { get; }
  protected virtual ISessionRepository SessionRepository { get; }

  public RenewSessionCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    ISessionQuerier sessionQuerier,
    ISessionRepository sessionRepository)
  {
    ApplicationContext = applicationContext;
    PasswordManager = passwordManager;
    PermissionService = permissionService;
    SessionQuerier = sessionQuerier;
    SessionRepository = sessionRepository;
  }

  public virtual async Task<SessionDto> HandleAsync(RenewSessionCommand command, CancellationToken cancellationToken)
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

    Session session = await SessionRepository.LoadAsync(refreshToken.SessionId, cancellationToken)
      ?? throw new SessionNotFoundException(ApplicationContext.Realm?.Id, refreshToken.SessionId, nameof(payload.RefreshToken));
    await PermissionService.CheckAsync(Actions.Renew, session, cancellationToken);

    if (session.SecretHash is null)
    {
      throw new SessionIsNotPersistentException(ApplicationContext.Realm?.Id, session.Id);
    }

    Password oldSecret = PasswordManager.Decode(session.SecretHash);
    if (!oldSecret.IsMatch(refreshToken.Secret))
    {
      throw new IncorrectSessionSecretException(ApplicationContext.Realm?.Id, session.Id, refreshToken.Secret);
    }

    Password newSecret = PasswordManager.GenerateBase64(RefreshToken.SecretLength, out string secretString);
    session.Renew(newSecret, payload.CustomAttributes.ToValueObjects(), renewedOn: null, ApplicationContext.Party);

    SessionRepository.Update(session);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    SessionDto dto = await SessionQuerier.ReadAsync(session, cancellationToken);
    dto.RefreshToken = new RefreshToken(session.Id, secretString).ToString();
    return dto;
  }
}
