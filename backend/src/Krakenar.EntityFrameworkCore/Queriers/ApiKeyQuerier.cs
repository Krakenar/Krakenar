using Krakenar.Contracts.Actors;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class ApiKeyQuerier : IApiKeyQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public ApiKeyQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<ApiKeyDto> ReadAsync(ApiKey apiKey, CancellationToken cancellationToken)
  {
    return await ReadAsync(apiKey.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The API key entity 'StreamId={apiKey.Id}' was not found.");
  }
  public async Task<ApiKeyDto?> ReadAsync(ApiKeyId id, CancellationToken cancellationToken)
  {
    ApiKeyEntity? apiKey = await _database.ApiKeys.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Roles).ThenInclude(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return apiKey is null ? null : await MapAsync(apiKey, cancellationToken);
  }
  public async Task<ApiKeyDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ApiKeyEntity? apiKey = await _database.ApiKeys.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Roles).ThenInclude(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return apiKey is null ? null : await MapAsync(apiKey, cancellationToken);
  }

  public async Task<SearchResults<ApiKeyDto>> SearchAsync(SearchApiKeysPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): search
  }

  private async Task<ApiKeyDto> MapAsync(ApiKeyEntity apiKey, CancellationToken cancellationToken)
  {
    return (await MapAsync([apiKey], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<ApiKeyDto>> MapAsync(IEnumerable<ApiKeyEntity> apiKeys, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = apiKeys.SelectMany(apiKey => apiKey.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return apiKeys.Select(mapper.ToApiKey).ToList().AsReadOnly();
  }
}
