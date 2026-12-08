using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions.Validators;
using Krakenar.Core.Users;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Commands;

public record CreateSessionCommand(CreateSessionPayload Payload) : ICommand<SessionDto>;

public class CreateSessionCommandHandler : ICommandHandler<CreateSessionCommand, SessionDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual ISessionQuerier SessionQuerier { get; }
  protected virtual ISessionRepository SessionRepository { get; }

  public CreateSessionCommandHandler(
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

  public virtual async Task<SessionDto> HandleAsync(CreateSessionCommand command, CancellationToken cancellationToken)
  {
    CreateSessionPayload payload = command.Payload;
    new CreateSessionValidator().ValidateAndThrow(payload);

    User user = null!; // TODO(fpion): find
    await PermissionService.CheckAsync(Actions.CreateSession, user, cancellationToken);

    Password? secret = null; // TODO(fpion): generate & hash

    Session session = new(user, secret, payload.CustomAttributes.ToValueObjects(), id: null, createdOn: null, ApplicationContext.Party);

    SessionRepository.Add(session);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await SessionQuerier.ReadAsync(session, cancellationToken);
  }
}
