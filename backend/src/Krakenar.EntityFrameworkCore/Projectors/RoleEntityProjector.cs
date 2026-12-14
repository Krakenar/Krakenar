using Krakenar.Core;
using Krakenar.Core.Roles;
using Krakenar.Core.Roles.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class RoleEntityProjector : IProjector<RoleId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public RoleEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(RoleId roleId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    RoleEntity? role = await _database.Roles.SingleOrDefaultAsync(x => x.StreamId == roleId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is RoleCreated created)
      {
        if (role is not null)
        {
          throw new InvalidStreamVersionException(role, expectedVersion);
        }

        role = new RoleEntity(roleId, _applicationContext.RealmRowId, created);
        _database.Roles.Add(role);
      }
      else if (role is null)
      {
        throw new InvalidStreamVersionException(roleId.Value, expectedVersion);
      }
      else if (role.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(role, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case RoleDeleted:
            _database.Roles.Remove(role);
            break;
          case RoleUniqueNameChanged uniqueNameChanged:
            role.Apply(uniqueNameChanged);
            break;
          case RoleUpdated updated:
            role.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<RoleEntity>(change);
        }
      }
    }
  }
}
