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
            await DeleteAsync(realm, cancellationToken);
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

  private async Task DeleteAsync(RealmEntity realm, CancellationToken cancellationToken)
  {
    // Contents
    await _database.ContentLocales.Where(x => x.Content!.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.Contents.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.ContentTypes.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.FieldTypes.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);

    // Messaging
    await _database.Messages.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.Templates.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.Senders.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);

    // Localization
    await _database.Languages.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);

    // Identity
    await _database.Sessions.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.OneTimePasswords.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.Users.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.ApiKeys.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);
    await _database.Roles.Where(x => x.RealmId == realm.RealmId).ExecuteDeleteAsync(cancellationToken);

    await _database.Actors.Where(x => x.RealmId == realm.RealmId).ExecuteUpdateAsync(
      setters => setters.SetProperty(x => x.IsDeleted, true).SetProperty(x => x.RealmId, (int?)null),
      cancellationToken);

    _database.Realms.Remove(realm);
  }
}
