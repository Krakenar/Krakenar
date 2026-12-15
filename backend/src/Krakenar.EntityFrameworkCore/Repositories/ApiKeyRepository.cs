using Krakenar.Core;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Roles;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.Infrastructure;
using Logitar;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class ApiKeyRepository : Repository, IApiKeyRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<ApiKeyId>> _projectors;

  public ApiKeyRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<ApiKeyId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task AuthenticateAsync(ApiKey apiKey, CancellationToken cancellationToken)
  {
    DateTime authenticatedOn = _applicationContext.Timestamp.AsUniversalTime();
    await _database.ApiKeys
      .Where(x => x.StreamId == apiKey.Id.Value && (x.AuthenticatedOn == null || x.AuthenticatedOn < authenticatedOn))
      .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.AuthenticatedOn, authenticatedOn), cancellationToken);
  }

  public async Task<ApiKey?> LoadAsync(ApiKeyId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<ApiKey>(id.StreamId, cancellationToken);
  }
  public async Task<IReadOnlyCollection<ApiKey>> LoadAsync(IEnumerable<ApiKeyId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<ApiKey>(ids.Select(id => id.StreamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<ApiKey>> LoadAsync(RoleId roleId, CancellationToken cancellationToken)
  {
    string[] streamIds = await _database.ApiKeys
      .Where(x => x.Roles.Any(role => role.StreamId == roleId.Value))
      .Select(x => x.StreamId)
      .ToArrayAsync(cancellationToken);
    return await LoadAsync(streamIds.Select(streamId => new ApiKeyId(streamId)), cancellationToken);
  }

  public async Task SaveAsync(ApiKey apiKey, CancellationToken cancellationToken)
  {
    await SaveAsync([apiKey], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<ApiKey> apiKeys, CancellationToken cancellationToken)
  {
    foreach (ApiKey apiKey in apiKeys)
    {
      if (apiKey.HasChanges)
      {
        EventStore.Append(apiKey.StreamId, apiKey.Changes);

        foreach (IProjector<ApiKeyId> projector in _projectors)
        {
          await projector.ProjectAsync(apiKey.Id, apiKey.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (ApiKey apiKey in apiKeys)
    {
      apiKey.ClearChanges();
    }
  }
}
