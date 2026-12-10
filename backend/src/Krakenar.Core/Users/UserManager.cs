using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Passwords;
using Krakenar.Core.Users.Events;

namespace Krakenar.Core.Users;

public interface IUserManager
{
  //Task AuthenticateAsync(User user, CancellationToken cancellationToken = default);
  //Task AuthenticateAsync(User user, string? password, CancellationToken cancellationToken = default);
  Task EnsureUniqueAsync(User user, CancellationToken cancellationToken = default);
  Task<UserAggregate?> ResolveAsync(string value, CancellationToken cancellationToken = default);
  Task<UserAggregate?> ResolveAsync(string value, bool includeIds, CancellationToken cancellationToken = default);
}

public class UserManager : IUserManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPasswordManager PasswordManager { get; }
  protected virtual IUserQuerier UserQuerier { get; }
  protected virtual IUserRepository UserRepository { get; }

  public UserManager(
    IApplicationContext applicationContext,
    IPasswordManager passwordManager,
    IUserQuerier userQuerier,
    IUserRepository userRepository)
  {
    ApplicationContext = applicationContext;
    PasswordManager = passwordManager;
    UserQuerier = userQuerier;
    UserRepository = userRepository;
  }

  #region TODO(fpion): refactor
  //public virtual async Task AuthenticateAsync(User user, CancellationToken cancellationToken)
  //{
  //  await AuthenticateAsync(user, password: null, cancellationToken);
  //}
  //public virtual Task AuthenticateAsync(User user, string? password, CancellationToken cancellationToken)
  //{
  //  if (password is not null)
  //  {
  //    if (user.PasswordHash is null)
  //    {
  //      throw new UserHasNoPasswordException(ApplicationContext.Realm?.Id, user.Id);
  //    }

  //    Password storedPassword = PasswordManager.Decode(user.PasswordHash);
  //    if (!storedPassword.IsMatch(password))
  //    {
  //      throw new IncorrectUserPasswordException(ApplicationContext.Realm?.Id, user.Id, password);
  //    }
  //  }

  //  if (ApplicationContext.RequireConfirmedAccount && !user.IsConfirmed)
  //  {
  //    throw new UserIsNotConfirmedException(ApplicationContext.Realm?.Id, user.Id);
  //  }

  //  user.Authenticate();

  //  return Task.CompletedTask;
  //}
  #endregion

  public virtual async Task EnsureUniqueAsync(User user, CancellationToken cancellationToken)
  {
    string? uniqueName = null;
    EmailDto? email = null;
    Dictionary<string, string> identifiers = [];
    foreach (HistoryEvent change in user.Changes)
    {
      if (change is UserCreated created)
      {
        uniqueName = created.UniqueName;
      }
      else if (change is UserUniqueNameChanged changed)
      {
        uniqueName = changed.UniqueName.New;
      }
      else if (change is UserEmailChanged emailChanged && emailChanged.Address.New is not null)
      {
        email = new EmailDto(emailChanged.Address.New);
      }
      else if (change is UserIdentifierChanged identifierChanged && identifierChanged.Value.New is not null)
      {
        identifiers[identifierChanged.Key] = identifierChanged.Value.New;
      }
    }

    if (uniqueName is not null)
    {
      Guid? id = await UserQuerier.FindIdAsync(user.UniqueName, cancellationToken);
      if (id.HasValue && id.Value != user.Id)
      {
        // TODO(fpion): throw new UniqueNameAlreadyUsedException(user.Realm?.Id, User.EntityType, user.Id, id.Value, uniqueName, nameof(User.UniqueName));
      }
    }

    if (ApplicationContext.RequireUniqueEmail && email is not null)
    {
      IEnumerable<Guid> conflictIds = (await UserQuerier.FindIdsAsync(email, cancellationToken)).Except([user.Id]);
      if (conflictIds.Any())
      {
        throw new EmailAddressAlreadyUsedException(ApplicationContext.Realm?.Id, user.Id, conflictIds, email.Address, nameof(User.EmailAddress));
      }
    }

    foreach (KeyValuePair<string, string> identifier in identifiers)
    {
      CustomIdentifierDto dto = new(identifier);
      Guid? id = await UserQuerier.FindIdAsync(dto, cancellationToken);
      if (id.HasValue && id.Value != user.Id)
      {
        throw new CustomIdentifierAlreadyUsedException(ApplicationContext.Realm?.Id, User.EntityType, user.Id, id.Value, identifier.Key, identifier.Value);
      }
    }
  }

  public virtual async Task<UserAggregate?> ResolveAsync(string value, CancellationToken cancellationToken)
  {
    return await ResolveAsync(value, includeIds: false, cancellationToken);
  }
  public virtual async Task<UserAggregate?> ResolveAsync(string value, bool includeIds, CancellationToken cancellationToken)
  {
    UserAggregate? user;

    if (includeIds && Guid.TryParse(value, out Guid entityId))
    {
      UserId userId = new(ApplicationContext.RealmId, entityId);
      user = await UserRepository.LoadAsync(userId, cancellationToken);
      if (user is not null)
      {
        return user;
      }
    }

    user = await UserRepository.LoadAsync(value, cancellationToken);
    if (user is not null)
    {
      return user;
    }

    if (ApplicationContext.RequireUniqueEmail)
    {
      EmailDto email = new(value);
      IReadOnlyCollection<UserAggregate> users = await UserRepository.LoadAsync(email, cancellationToken);
      if (users.Count == 1)
      {
        return users.Single();
      }
    }

    if (includeIds)
    {
      int index = value.IndexOf(':');
      if (index >= 0)
      {
        CustomIdentifierDto customIdentifier = new(value[..index], value[(index + 1)..]);
        user = await UserRepository.LoadAsync(customIdentifier, cancellationToken);
        if (user is not null)
        {
          return user;
        }
      }
    }

    return null;
  }
}
