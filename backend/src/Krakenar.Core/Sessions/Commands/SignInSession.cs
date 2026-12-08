using FluentValidation;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Sessions.Validators;
using Krakenar.Core.Users;
using Logitar.CQRS;

namespace Krakenar.Core.Sessions.Commands;

public record SignInSessionCommand(SignInSessionPayload Payload) : ICommand<SessionDto>;

public class SignInSessionCommandHandler : ICommandHandler<SignInSessionCommand, SessionDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPasswordManager PasswordManager { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual ISessionQuerier SessionQuerier { get; }
  protected virtual ISessionRepository SessionRepository { get; }
  protected virtual IUserManager UserManager { get; }
  protected virtual IUserRepository UserRepository { get; }

  public SignInSessionCommandHandler(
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

  public virtual async Task<SessionDto> HandleAsync(SignInSessionCommand command, CancellationToken cancellationToken)
  {
    SignInSessionPayload payload = command.Payload;
    new SignInSessionValidator().ValidateAndThrow(payload);

    User user = await UserManager.ResolveAsync(payload.Username, cancellationToken)
      ?? throw new UserNotFoundException(ApplicationContext.Realm?.Id, payload.Username, nameof(payload.Username));
    await PermissionService.CheckAsync(Actions.SignIn, user, cancellationToken);

    await UserManager.AuthenticateAsync(user, payload.Password, cancellationToken);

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
