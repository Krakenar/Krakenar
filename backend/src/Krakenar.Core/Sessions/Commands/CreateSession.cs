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
  protected virtual IPasswordManager PasswordManager { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual ISessionQuerier SessionQuerier { get; }
  protected virtual ISessionRepository SessionRepository { get; }
  protected virtual IUserManager UserManager { get; }
  protected virtual IUserRepository UserRepository { get; }

  public CreateSessionCommandHandler(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IPermissionService permissionService,
    ISessionQuerier sessionQuerier,
    ISessionRepository sessionRepository,
    IUserManager userManager,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PasswordManager = passwordManager;
    PermissionService = permissionService;
    SessionQuerier = sessionQuerier;
    SessionRepository = sessionRepository;
    UserManager = userManager;
    UserRepository = userRepository;
  }

  public virtual async Task<SessionDto> HandleAsync(CreateSessionCommand command, CancellationToken cancellationToken)
  {
    CreateSessionPayload payload = command.Payload;
    new CreateSessionValidator().ValidateAndThrow(payload);

    User user = await UserManager.ResolveAsync(payload.User, includeIds: true, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, User.EntityType, payload.User, nameof(payload.User));
    await PermissionService.CheckAsync(Actions.CreateSession, user, cancellationToken);

    await UserManager.AuthenticateAsync(user, cancellationToken);

    Password? secret = null;
    string? secretString = null;
    if (payload.IsPersistent)
    {
      secret = PasswordManager.GenerateBase64(RefreshToken.SecretLength, out secretString);
    }

    Session session = new(user, secret, payload.CustomAttributes.ToValueObjects(), id: null, user.AuthenticatedOn, ApplicationContext.Party);

    UserRepository.Update(user);
    SessionRepository.Add(session);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    SessionDto dto = await SessionQuerier.ReadAsync(session, cancellationToken);
    if (secretString is not null)
    {
      dto.RefreshToken = new RefreshToken(session.Id, secretString).ToString();
    }
    return dto;
  }
}
