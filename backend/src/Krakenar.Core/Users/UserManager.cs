using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Users.Events;

namespace Krakenar.Core.Users;

public interface IUserManager
{
  Task EnsureUniqueAsync(User user, CancellationToken cancellationToken = default);
}

public class UserManager : IUserManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IUserQuerier UserQuerier { get; }

  public UserManager(IApplicationContext applicationContext, IUserQuerier userQuerier)
  {
    ApplicationContext = applicationContext;
    UserQuerier = userQuerier;
  }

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
        throw new UniqueNameAlreadyUsedException(user.Realm?.Id, User.EntityType, user.Id, id.Value, uniqueName, nameof(User.UniqueName));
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
}
