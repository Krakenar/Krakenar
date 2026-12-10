using Krakenar.Core.Users;

namespace Krakenar.Core.Passwords;

public interface IOneTimePasswordRepository
{
  Task<OneTimePassword?> LoadAsync(OneTimePasswordId id, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<OneTimePassword>> LoadAsync(IEnumerable<OneTimePasswordId> ids, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<OneTimePassword>> LoadAsync(UserId userId, CancellationToken cancellationToken = default);

  Task SaveAsync(OneTimePassword oneTimePassword, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<OneTimePassword> oneTimePasswords, CancellationToken cancellationToken = default);
}
