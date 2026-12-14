using Krakenar.Core;
using Krakenar.Core.Sessions;
using Krakenar.Core.Sessions.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class SessionEntityProjector : IProjector<SessionId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public SessionEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(SessionId sessionId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    SessionEntity? session = await _database.Sessions.SingleOrDefaultAsync(x => x.StreamId == sessionId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is SessionCreated created)
      {
        if (session is not null)
        {
          throw new InvalidStreamVersionException(session, expectedVersion);
        }

        int userId = await _database.Users
          .Where(x => x.StreamId == created.UserId.Value)
          .Select(x => (int?)x.UserId)
          .SingleOrDefaultAsync(cancellationToken)
          ?? throw new InvalidOperationException($"The user entity 'StreamId={created.UserId}' was not found.");

        session = new SessionEntity(sessionId, _applicationContext.RealmRowId, userId, created);
        _database.Sessions.Add(session);
      }
      else if (session is null)
      {
        throw new InvalidStreamVersionException(sessionId.Value, expectedVersion);
      }
      else if (session.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(session, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case SessionDeleted:
            _database.Sessions.Remove(session);
            break;
          case SessionRenewed renewed:
            session.Apply(renewed);
            break;
          case SessionSignedOut signedOut:
            session.Apply(signedOut);
            break;
          default:
            throw new EventNotSupportedException<SessionEntity>(change);
        }
      }
    }
  }
}
