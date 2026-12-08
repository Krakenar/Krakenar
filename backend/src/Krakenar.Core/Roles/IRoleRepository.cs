namespace Krakenar.Core.Roles;

public interface IRoleRepository
{
  void Add(Role role);
  void Remove(Role role);
  void Update(Role role);

  Task<Role?> LoadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<Role?> LoadAsync(string uniqueName, CancellationToken cancellationToken = default);
}
