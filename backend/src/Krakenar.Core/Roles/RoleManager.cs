using Krakenar.Core.Roles.Events;

namespace Krakenar.Core.Roles;

public interface IRoleManager
{
  Task<Role> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken = default);
  Task SaveAsync(Role role, CancellationToken cancellationToken = default);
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

  public virtual async Task<Role> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken)
  {
    if (Guid.TryParse(idOrUniqueName, out Guid entityId))
    {
      RoleId roleId = new(ApplicationContext.RealmId, entityId);
      Role? role = await RoleRepository.LoadAsync(roleId, cancellationToken);
      if (role is not null)
      {
        return role;
      }
    }

    return await RoleRepository.LoadAsync(idOrUniqueName, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.RealmId, Role.EntityType, idOrUniqueName, propertyName);
  }

  public virtual async Task SaveAsync(Role role, CancellationToken cancellationToken)
  {
    if (role.Changes.Any(change => change is RoleCreated || change is RoleUniqueNameChanged))
    {
      RoleId? conflictId = await RoleQuerier.FindIdAsync(role.UniqueName.Value, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, role.Id))
      {
        throw new UniqueNameAlreadyUsedException(role, conflictId);
      }
    }

    await RoleRepository.SaveAsync(role, cancellationToken);
  }
}
