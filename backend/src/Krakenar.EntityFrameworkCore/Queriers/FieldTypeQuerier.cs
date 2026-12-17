using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class FieldTypeQuerier : IFieldTypeQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public FieldTypeQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<FieldTypeId?> FindIdAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.FieldTypes.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new FieldTypeId(streamId);
  }

  public async Task<FieldTypeDto> ReadAsync(FieldType fieldType, CancellationToken cancellationToken)
  {
    return await ReadAsync(fieldType.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The field type entity 'StreamId={fieldType.Id}' was not found.");
  }
  public async Task<FieldTypeDto?> ReadAsync(FieldTypeId id, CancellationToken cancellationToken)
  {
    FieldTypeEntity? fieldType = await _database.FieldTypes.AsNoTracking()
      .Include(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return fieldType is null ? null : await MapAsync(fieldType, cancellationToken);
  }
  public async Task<FieldTypeDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    FieldTypeEntity? fieldType = await _database.FieldTypes.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return fieldType is null ? null : await MapAsync(fieldType, cancellationToken);
  }
  public async Task<FieldTypeDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    FieldTypeEntity? fieldType = await _database.FieldTypes.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName), cancellationToken);
    return fieldType is null ? null : await MapAsync(fieldType, cancellationToken);
  }

  public async Task<SearchResults<FieldTypeDto>> SearchAsync(SearchFieldTypesPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<FieldTypeEntity> query = _database.FieldTypes.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => fieldType
        => EF.Functions.Like(fieldType.UniqueName, pattern, @"\")
        || EF.Functions.Like(fieldType.DisplayName, pattern, @"\"));

    if (payload.DataType.HasValue)
    {
      query = query.Where(x => x.DataType == payload.DataType.Value);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<FieldTypeDto>(total);
    }

    IOrderedQueryable<FieldTypeEntity>? ordered = null;
    foreach (SortOption<FieldTypeSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case FieldTypeSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case FieldTypeSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.UniqueName) : query.OrderBy(x => x.DisplayName ?? x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.DisplayName ?? x.UniqueName));
          break;
        case FieldTypeSort.UniqueName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueName) : query.OrderBy(x => x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueName) : ordered.ThenBy(x => x.UniqueName));
          break;
        case FieldTypeSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.FieldTypeId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    FieldTypeEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<FieldTypeDto> fieldTypes = await MapAsync(entities, cancellationToken);

    return new SearchResults<FieldTypeDto>(fieldTypes, total);
  }

  private async Task<FieldTypeDto> MapAsync(FieldTypeEntity fieldType, CancellationToken cancellationToken)
  {
    return (await MapAsync([fieldType], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<FieldTypeDto>> MapAsync(IEnumerable<FieldTypeEntity> fieldTypes, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = fieldTypes.SelectMany(fieldType => fieldType.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return fieldTypes.Select(mapper.ToFieldType).ToList().AsReadOnly();
  }
}
