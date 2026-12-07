using Krakenar.Core.Roles.Events;

namespace Krakenar.Core.Roles;

public interface IRoleManager
{
  Task EnsureUniqueAsync(Role role, CancellationToken cancellationToken = default);
}

public class RoleManager : IRoleManager
{
  protected virtual IRoleQuerier RoleQuerier { get; }

  public RoleManager(IRoleQuerier roleQuerier)
  {
    RoleQuerier = roleQuerier;
  }

  public async Task EnsureUniqueAsync(Role role, CancellationToken cancellationToken)
  {
    string? uniqueName = null;
    foreach (HistoryEvent change in role.Changes)
    {
      if (change is RoleCreated created)
      {
        uniqueName = created.UniqueName;
      }
      else if (change is RoleUniqueNameChanged changed)
      {
        uniqueName = changed.UniqueName.New;
      }
    }

    if (uniqueName is not null)
    {
      Guid? id = await RoleQuerier.FindIdAsync(role.UniqueName, cancellationToken);
      if (id.HasValue && id.Value != role.Id)
      {
        throw new UniqueNameAlreadyUsedException(role.Realm?.Id, Role.EntityType, role.Id, id.Value, uniqueName, nameof(Role.UniqueName));
      }
    }
  }
}
