using Krakenar.Core;
using Krakenar.Core.Sessions;
using Krakenar.Core.Sessions.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class SessionEntityProjector : IProjector<SessionId>
{
  private readonly KrakenarContext _database;

  public SessionEntityProjector(KrakenarContext database)
  {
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

        UserEntity user = await _database.Users.SingleOrDefaultAsync(x => x.StreamId == created.UserId.Value, cancellationToken)
          ?? throw new InvalidOperationException($"The user entity 'StreamId={created.UserId}' was not found.");
        user.Authenticate(created.OccurredOn);

        session = new SessionEntity(sessionId, user.RealmId, user.UserId, created);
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
