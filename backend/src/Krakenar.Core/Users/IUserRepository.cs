namespace Krakenar.Core.Users;

public interface IUserRepository
{
  void Add(User user);
  void Remove(User user);
  void Update(User user);

  Task<User?> LoadAsync(Guid id, CancellationToken cancellationToken = default);
}
