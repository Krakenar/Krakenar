namespace Krakenar.Core.Sessions;

public interface ISessionRepository
{
  void Add(Session session);
  void Remove(Session session);
  void Update(Session session);

  Task<SessionAggregate?> LoadAsync(SessionId id, CancellationToken cancellationToken = default);
  Task<Session?> LoadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<Session>> LoadActiveAsync(Guid userId, CancellationToken cancellationToken = default);

  Task SaveAsync(SessionAggregate session, CancellationToken cancellationToken = default);
}
