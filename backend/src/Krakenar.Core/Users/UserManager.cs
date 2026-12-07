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
    }

    if (uniqueName is not null)
    {
      Guid? id = await UserQuerier.FindIdAsync(user.UniqueName, cancellationToken);
      if (id.HasValue && id.Value != user.Id)
      {
        throw new UniqueNameAlreadyUsedException(user.Realm?.Id, User.EntityType, user.Id, id.Value, uniqueName, nameof(User.UniqueName));
      }
    }

    if (ApplicationContext.RequireUniqueEmail)
    {
      // TODO(fpion): implement
    }

    // TODO(fpion): Custom Identifiers
  }
}
