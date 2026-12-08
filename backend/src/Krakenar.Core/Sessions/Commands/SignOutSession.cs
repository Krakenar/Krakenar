using Krakenar.Contracts.Sessions;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Commands;

public sealed record SignOutSessionCommand(Guid Id) : ICommand<SessionDto>;

internal sealed class SignOutSessionCommandHandler : ICommandHandler<SignOutSessionCommand, SessionDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ISessionQuerier _sessionQuerier;
  private readonly ISessionRepository _sessionRepository;

  public SignOutSessionCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ISessionQuerier sessionQuerier,
    ISessionRepository sessionRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _sessionQuerier = sessionQuerier;
    _sessionRepository = sessionRepository;
  }

  public async Task<SessionDto> HandleAsync(SignOutSessionCommand command, CancellationToken cancellationToken)
  {
    Session session = await _sessionRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, Session.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.SignOut, session, cancellationToken);

    session.SignOut(signedOutOn: null, _applicationContext.Party);

    _sessionRepository.Update(session);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _sessionQuerier.ReadAsync(session, cancellationToken);
  }
}
