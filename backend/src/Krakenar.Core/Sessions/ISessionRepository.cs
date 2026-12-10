using Krakenar.Core.Users;

namespace Krakenar.Core.Sessions;

public interface ISessionRepository
{
  Task<Session?> LoadAsync(SessionId id, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Session>> LoadAsync(IEnumerable<SessionId> ids, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Session>> LoadAsync(UserId userId, bool? isActive, CancellationToken cancellationToken = default);

  Task SaveAsync(Session session, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<Session> sessions, CancellationToken cancellationToken = default);
}
