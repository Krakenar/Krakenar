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
  protected virtual IPermissionService PermissionService { get; }
  protected virtual ISessionQuerier SessionQuerier { get; }
  protected virtual ISessionRepository SessionRepository { get; }

  public RenewSessionCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ISessionQuerier sessionQuerier,
    ISessionRepository sessionRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    SessionQuerier = sessionQuerier;
    SessionRepository = sessionRepository;
  }

  public virtual async Task<SessionDto> HandleAsync(RenewSessionCommand command, CancellationToken cancellationToken)
  {
    RenewSessionPayload payload = command.Payload;
    new RenewSessionValidator().ValidateAndThrow(payload);

    // TODO(fpion): validate refresh token

    Session session = null!; // TODO(fpion): find
    await PermissionService.CheckAsync(Actions.Renew, session, cancellationToken);

    Password newSecret = null!; // TODO(fpion): generate & hash

    session.Renew(currentSecret: string.Empty, newSecret, payload.CustomAttributes.ToValueObjects(), renewedOn: null, ApplicationContext.Party); // TODO(fpion): implement

    SessionRepository.Update(session);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await SessionQuerier.ReadAsync(session, cancellationToken);
  }
}
