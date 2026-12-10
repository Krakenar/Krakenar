using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Passwords;
using Krakenar.Core.Users.Events;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Users;

public interface IUserManager
{
  //Task AuthenticateAsync(User user, CancellationToken cancellationToken = default);
  //Task AuthenticateAsync(User user, string? password, CancellationToken cancellationToken = default);
  Task<User?> ResolveAsync(string value, CancellationToken cancellationToken = default);
  Task<User?> ResolveAsync(string value, bool includeIds, CancellationToken cancellationToken = default);
  Task SaveAsync(User user, CancellationToken cancellationToken = default);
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

  public virtual async Task<User?> ResolveAsync(string value, CancellationToken cancellationToken)
  {
    return await ResolveAsync(value, includeIds: false, cancellationToken);
  }
  public virtual async Task<User?> ResolveAsync(string value, bool includeIds, CancellationToken cancellationToken)
  {
    User? user;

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
      IReadOnlyCollection<User> users = await UserRepository.LoadAsync(email, cancellationToken);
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

  public virtual async Task SaveAsync(User user, CancellationToken cancellationToken)
  {
    bool hasUniqueNameChanged = false;
    bool hasEmailChanged = false;
    Dictionary<Identifier, CustomIdentifierValue> identifiers = [];
    foreach (DomainEvent change in user.Changes)
    {
      switch (change)
      {
        case UserCreated:
        case UserUniqueNameChanged:
          hasUniqueNameChanged = true;
          break;
        case UserEmailChanged:
          hasEmailChanged = true;
          break;
        case UserIdentifierChanged identifierChanged:
          identifiers[identifierChanged.Key] = identifierChanged.Value;
          break;
        case UserIdentifierRemoved identifierRemoved:
          identifiers.Remove(identifierRemoved.Key);
          break;
      }
    }

    if (hasUniqueNameChanged)
    {
      UserId? conflictId = await UserQuerier.FindIdAsync(user.UniqueName.Value, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, user.Id))
      {
        throw new UniqueNameAlreadyUsedException(user, conflictId);
      }
    }

    if (hasEmailChanged && user.Email is not null && ApplicationContext.RequireUniqueEmail)
    {
      IEnumerable<UserId> conflictIds = (await UserQuerier.FindIdsAsync(user.Email, cancellationToken)).Except([user.Id]);
      if (conflictIds.Any())
      {
        throw new EmailAddressAlreadyUsedException(user, conflictIds);
      }
    }

    foreach (KeyValuePair<Identifier, CustomIdentifierValue> identifier in identifiers)
    {
      CustomIdentifierDto customIdentifier = new(identifier.Key.Value, identifier.Value.Value);
      UserId? conflictId = await UserQuerier.FindIdAsync(customIdentifier, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, user.Id))
      {
        throw new CustomIdentifierAlreadyUsedException(user, conflictId, identifier.Key, identifier.Value);
      }
    }

    await UserRepository.SaveAsync(user, cancellationToken);
  }
}
