using Krakenar.Core.Sessions;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class SessionRepository : Repository, ISessionRepository
{
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<SessionId>> _projectors;

  public SessionRepository(
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<SessionId>> projectors) : base(eventStore)
  {
    _database = database;
    _projectors = projectors;
  }

  public async Task<Session?> LoadAsync(SessionId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Session>(id.StreamId, cancellationToken);
  }
  public async Task<IReadOnlyCollection<Session>> LoadAsync(IEnumerable<SessionId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<Session>(ids.Select(id => id.StreamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<Session>> LoadAsync(UserId userId, bool? isActive, CancellationToken cancellationToken)
  {
    IQueryable<SessionEntity> query = _database.Sessions.Where(x => x.User!.StreamId == userId.Value);
    if (isActive.HasValue)
    {
      query = query.Where(x => x.IsActive == isActive.Value);
    }
    string[] streamIds = await query.Select(x => x.StreamId).ToArrayAsync(cancellationToken);
    return await LoadAsync(streamIds.Select(streamId => new SessionId(streamId)), cancellationToken);
  }

  public async Task SaveAsync(Session session, CancellationToken cancellationToken)
  {
    await SaveAsync([session], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Session> sessions, CancellationToken cancellationToken)
  {
    foreach (Session session in sessions)
    {
      if (session.HasChanges)
      {
        EventStore.Append(session.StreamId, session.Changes);

        foreach (IProjector<SessionId> projector in _projectors)
        {
          await projector.ProjectAsync(session.Id, session.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Session session in sessions)
    {
      session.ClearChanges();
    }
  }
}
