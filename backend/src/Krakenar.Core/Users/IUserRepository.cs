using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Users;

public interface IUserRepository
{
  void Add(User user);
  void Remove(User user);
  void Update(User user);

  Task<UserAggregate?> LoadAsync(UserId id, CancellationToken cancellationToken = default);
  Task<User?> LoadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<UserAggregate?> LoadAsync(string uniqueName, CancellationToken cancellationToken = default);
  Task<UserAggregate?> LoadAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<UserAggregate>> LoadAsync(IEmail email, CancellationToken cancellationToken = default);

  Task SaveAsync(UserAggregate user, CancellationToken cancellationToken = default);
}
