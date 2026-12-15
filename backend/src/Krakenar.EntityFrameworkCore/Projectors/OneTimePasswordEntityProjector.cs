using Krakenar.Core;
using Krakenar.Core.Passwords;
using Krakenar.Core.Passwords.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class OneTimePasswordEntityProjector : IProjector<OneTimePasswordId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public OneTimePasswordEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(OneTimePasswordId oneTimePasswordId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    OneTimePasswordEntity? oneTimePassword = await _database.OneTimePasswords
      .SingleOrDefaultAsync(x => x.StreamId == oneTimePasswordId.Value, cancellationToken);

    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is OneTimePasswordCreated created)
      {
        if (oneTimePassword is not null)
        {
          throw new InvalidStreamVersionException(oneTimePassword, expectedVersion);
        }

        int? realmId;
        int? userId = null;
        if (created.UserId is null)
        {
          realmId = _applicationContext.RealmRowId;
        }
        else
        {
          UserEntity user = await _database.Users.SingleOrDefaultAsync(x => x.StreamId == created.UserId.Value, cancellationToken)
            ?? throw new InvalidOperationException($"The user entity 'StreamId={created.UserId}' was not found.");
          realmId = user.RealmId;
          userId = user.UserId;
        }

        oneTimePassword = new OneTimePasswordEntity(oneTimePasswordId, realmId, userId, created);
        _database.OneTimePasswords.Add(oneTimePassword);
      }
      else if (oneTimePassword is null)
      {
        throw new InvalidStreamVersionException(oneTimePasswordId.Value, expectedVersion);
      }
      else if (oneTimePassword.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(oneTimePassword, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case OneTimePasswordDeleted:
            _database.OneTimePasswords.Remove(oneTimePassword);
            break;
          case OneTimePasswordValidationFailed failed:
            oneTimePassword.Apply(failed);
            break;
          case OneTimePasswordValidationSucceeded succeeded:
            oneTimePassword.Apply(succeeded);
            break;
          default:
            throw new EventNotSupportedException<OneTimePasswordEntity>(change);
        }
      }
    }
  }
}
