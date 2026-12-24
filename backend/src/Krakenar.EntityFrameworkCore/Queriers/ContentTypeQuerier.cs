using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class ContentTypeQuerier : IContentTypeQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public ContentTypeQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
  {
    return await _database.ContentTypes.WhereRealm(_applicationContext.RealmId).AnyAsync(x => x.Id == id, cancellationToken);
  }
  public async Task<ContentTypeId?> FindIdAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.ContentTypes
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new ContentTypeId(streamId);
  }

  public async Task<ContentTypeDto> ReadAsync(ContentType contentType, CancellationToken cancellationToken)
  {
    return await ReadAsync(contentType.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The content type entity 'StreamId={contentType.Id}' was not found.");
  }
  public async Task<ContentTypeDto?> ReadAsync(ContentTypeId id, CancellationToken cancellationToken)
  {
    ContentTypeEntity? contentType = await _database.ContentTypes.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Fields).ThenInclude(x => x.FieldType).ThenInclude(x => x!.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return contentType is null ? null : await MapAsync(contentType, cancellationToken);
  }
  public async Task<ContentTypeDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ContentTypeEntity? contentType = await _database.ContentTypes.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Fields).ThenInclude(x => x.FieldType).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return contentType is null ? null : await MapAsync(contentType, cancellationToken);
  }
  public async Task<ContentTypeDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    ContentTypeEntity? contentType = await _database.ContentTypes.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Fields).ThenInclude(x => x.FieldType).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName), cancellationToken);
    return contentType is null ? null : await MapAsync(contentType, cancellationToken);
  }

  public async Task<SearchResults<ContentTypeDto>> SearchAsync(SearchContentTypesPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<ContentTypeEntity> query = _database.ContentTypes.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => contentType
        => EF.Functions.Like(contentType.UniqueName, pattern, @"\")
        || EF.Functions.Like(contentType.DisplayName, pattern, @"\"));

    if (payload.IsInvariant.HasValue)
    {
      query = query.Where(x => x.IsInvariant == payload.IsInvariant.Value);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<ContentTypeDto>(total);
    }

    IOrderedQueryable<ContentTypeEntity>? ordered = null;
    foreach (SortOption<ContentTypeSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case ContentTypeSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case ContentTypeSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.UniqueName) : query.OrderBy(x => x.DisplayName ?? x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.DisplayName ?? x.UniqueName));
          break;
        case ContentTypeSort.UniqueName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueName) : query.OrderBy(x => x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueName) : ordered.ThenBy(x => x.UniqueName));
          break;
        case ContentTypeSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.ContentTypeId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    ContentTypeEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<ContentTypeDto> contentTypes = await MapAsync(entities, cancellationToken);

    return new SearchResults<ContentTypeDto>(contentTypes, total);
  }

  private async Task<ContentTypeDto> MapAsync(ContentTypeEntity contentType, CancellationToken cancellationToken)
  {
    return (await MapAsync([contentType], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<ContentTypeDto>> MapAsync(IEnumerable<ContentTypeEntity> contentTypes, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = contentTypes.SelectMany(contentType => contentType.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return contentTypes.Select(mapper.ToContentType).ToList().AsReadOnly();
  }
}
