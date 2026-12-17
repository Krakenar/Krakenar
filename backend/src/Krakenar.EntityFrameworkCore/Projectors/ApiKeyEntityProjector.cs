using Krakenar.Core;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.ApiKeys.Events;
using Krakenar.Core.Roles;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class ApiKeyEntityProjector : IProjector<ApiKeyId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public ApiKeyEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(ApiKeyId apiKeyId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    ApiKeyEntity? apiKey = await _database.ApiKeys
      .Include(x => x.Roles).ThenInclude(x => x.Role)
      .SingleOrDefaultAsync(x => x.StreamId == apiKeyId.Value, cancellationToken);
    ActorEntity? actor = await _database.Actors.SingleOrDefaultAsync(x => x.Key == apiKeyId.Value, cancellationToken);

    bool deleted = false;
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is ApiKeyCreated created)
      {
        if (apiKey is not null)
        {
          throw new InvalidStreamVersionException(apiKey, expectedVersion);
        }

        apiKey = new ApiKeyEntity(apiKeyId, _applicationContext.RealmRowId, created);
        _database.ApiKeys.Add(apiKey);
      }
      else if (apiKey is null)
      {
        throw new InvalidStreamVersionException(apiKeyId.Value, expectedVersion);
      }
      else if (apiKey.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(apiKey, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case ApiKeyDeleted:
            deleted = true;
            _database.ApiKeys.Remove(apiKey);
            break;
          case ApiKeyRoleAssigned roleAssigned:
            RoleEntity role = await FindRoleAsync(roleAssigned.RoleId, cancellationToken);
            apiKey.Apply(role, roleAssigned);
            break;
          case ApiKeyRoleUnassigned roleUnassigned:
            apiKey.Apply(roleUnassigned);
            break;
          case ApiKeyUpdated updated:
            apiKey.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<ApiKeyEntity>(change);
        }
      }
    }

    if (apiKey is not null)
    {
      if (actor is null)
      {
        actor = new ActorEntity(apiKey);
        _database.Actors.Add(actor);
      }
      else
      {
        actor.Update(apiKey);
      }

      if (deleted)
      {
        actor.Delete();
      }
    }
  }

  private async Task<RoleEntity> FindRoleAsync(RoleId roleId, CancellationToken cancellationToken)
  {
    return await _database.Roles.SingleOrDefaultAsync(x => x.StreamId == roleId.Value, cancellationToken)
      ?? throw new InvalidOperationException($"The role entity 'StreamId={roleId}' was not found.");
  }
}
