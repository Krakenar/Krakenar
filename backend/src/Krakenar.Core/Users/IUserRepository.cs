using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Roles;

namespace Krakenar.Core.Users;

public interface IUserRepository
{
  Task<User?> LoadAsync(UserId id, CancellationToken cancellationToken = default);
  Task<User?> LoadAsync(string uniqueName, CancellationToken cancellationToken = default);
  Task<User?> LoadAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<User>> LoadAsync(IEnumerable<UserId> ids, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<User>> LoadAsync(IEmail email, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<User>> LoadAsync(RoleId roleId, CancellationToken cancellationToken = default);

  Task AuthenticateAsync(User user, CancellationToken cancellationToken = default);
  Task SaveAsync(User user, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<User> users, CancellationToken cancellationToken = default);
}
