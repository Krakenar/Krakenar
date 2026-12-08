using Krakenar.Core.Roles.Events;

namespace Krakenar.Core.Roles;

public interface IRoleManager
{
  Task EnsureUniqueAsync(Role role, CancellationToken cancellationToken = default);
  Task<Role> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken = default);
}

public class RoleManager : IRoleManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IRoleQuerier RoleQuerier { get; }
  protected virtual IRoleRepository RoleRepository { get; }

  public RoleManager(IApplicationContext applicationContext, IRoleQuerier roleQuerier, IRoleRepository roleRepository)
  {
    ApplicationContext = applicationContext;
    RoleQuerier = roleQuerier;
    RoleRepository = roleRepository;
  }

  public virtual async Task EnsureUniqueAsync(Role role, CancellationToken cancellationToken)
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

  public virtual async Task<Role> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken)
  {
    if (Guid.TryParse(idOrUniqueName, out Guid id))
    {
      Role? role = await RoleRepository.LoadAsync(id, cancellationToken);
      if (role is not null)
      {
        return role;
      }
    }

    return await RoleRepository.LoadAsync(idOrUniqueName, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, Role.EntityType, idOrUniqueName, propertyName);
  }
}
