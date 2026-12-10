namespace Krakenar.Core.Roles;

public interface IRoleRepository
{
  Task<Role?> LoadAsync(RoleId id, CancellationToken cancellationToken = default);
  Task<Role?> LoadAsync(string uniqueName, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Role>> LoadAsync(IEnumerable<RoleId> ids, CancellationToken cancellationToken = default);

  Task SaveAsync(Role role, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<Role> roles, CancellationToken cancellationToken = default);
}
