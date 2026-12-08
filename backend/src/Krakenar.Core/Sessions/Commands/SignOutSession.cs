using Krakenar.Contracts.Sessions;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Commands;

public record SignOutSessionCommand(Guid Id) : ICommand<SessionDto>;

public class SignOutSessionCommandHandler : ICommandHandler<SignOutSessionCommand, SessionDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual ISessionQuerier SessionQuerier { get; }
  protected virtual ISessionRepository SessionRepository { get; }

  public SignOutSessionCommandHandler(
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

  public virtual async Task<SessionDto> HandleAsync(SignOutSessionCommand command, CancellationToken cancellationToken)
  {
    Session session = await SessionRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, Session.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.SignOut, session, cancellationToken);

    session.SignOut(signedOutOn: null, ApplicationContext.Party);

    SessionRepository.Update(session);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await SessionQuerier.ReadAsync(session, cancellationToken);
  }
}
