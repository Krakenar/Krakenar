using Krakenar.Core;
using Krakenar.Core.Realms;
using Krakenar.Core.Realms.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class RealmEntityProjector : IProjector<RealmId>
{
  private readonly KrakenarContext _database;

  public RealmEntityProjector(KrakenarContext database)
  {
    _database = database;
  }

  public async Task ProjectAsync(RealmId realmId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    RealmEntity? realm = await _database.Realms.SingleOrDefaultAsync(x => x.StreamId == realmId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is RealmCreated created)
      {
        if (realm is not null)
        {
          throw new InvalidStreamVersionException(realm, expectedVersion);
        }

        realm = new RealmEntity(realmId, created);
        _database.Realms.Add(realm);
      }
      else if (realm is null)
      {
        throw new InvalidStreamVersionException(realmId.Value, expectedVersion);
      }
      else if (realm.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(realm, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case RealmDeleted:
            _database.Realms.Remove(realm);
            break;
          case RealmSigningKeyRotated signingKeyRotated:
            realm.Apply(signingKeyRotated);
            break;
          case RealmUniqueSlugChanged uniqueSlugChanged:
            realm.Apply(uniqueSlugChanged);
            break;
          case RealmUpdated updated:
            realm.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<RealmEntity>(change);
        }
      }
    }
  }
}
