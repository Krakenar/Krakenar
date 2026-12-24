using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class ContentQuerier : IContentQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public ContentQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<IReadOnlyCollection<FieldValueConflict>> FindConflictsAsync(
    ContentTypeId contentTypeId,
    ContentId contentId,
    LanguageId? languageId,
    ContentStatus status,
    IReadOnlyDictionary<Guid, FieldValue> fieldValues,
    CancellationToken cancellationToken)
  {
    HashSet<string> keys = fieldValues.Select(UniqueIndexEntity.CreateKey).ToHashSet();

    var conflicts = await _database.UniqueIndex
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.ContentType!.StreamId == contentTypeId.Value
        && (languageId == null ? x.LanguageId == null : x.Language!.StreamId == languageId.Value)
        && x.Status == status
        && keys.Contains(x.Key)
        && x.Content!.StreamId != contentId.Value)
      .Select(x => new
      {
        FieldDefinitionId = x.FieldDefinition!.Id,
        ContentId = x.Content!.StreamId
      })
      .ToArrayAsync(cancellationToken);

    return conflicts.Select(conflict => new FieldValueConflict(conflict.FieldDefinitionId, new ContentId(conflict.ContentId))).ToList().AsReadOnly();
  }
  public async Task<IReadOnlyDictionary<Guid, Guid>> FindContentTypeIdsAsync(IEnumerable<Guid> contentIds, CancellationToken cancellationToken)
  {
    HashSet<Guid> distinctIds = contentIds.ToHashSet();
    return await _database.Contents
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => distinctIds.Contains(x.Id))
      .Select(x => new
      {
        ContentId = x.Id,
        ContentTypeId = x.ContentType!.Id
      })
      .ToDictionaryAsync(x => x.ContentId, x => x.ContentTypeId, cancellationToken);
  }
  public async Task<ContentId?> FindIdAsync(ContentTypeId contentTypeId, LanguageId? languageId, UniqueName uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.ContentLocales
      .Where(x => x.Content!.ContentType!.StreamId == contentTypeId.Value
        && (languageId == null ? x.LanguageId == null : x.Language!.StreamId == languageId.Value)
        && x.UniqueNameNormalized == uniqueName.Normalized)
      .Select(x => x.Content!.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new ContentId(streamId);
  }
  public async Task<ContentId?> FindPublishedIdAsync(ContentTypeId contentTypeId, LanguageId? languageId, UniqueName uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.PublishedContents
      .Where(x => x.Content!.ContentType!.StreamId == contentTypeId.Value
        && (languageId == null ? x.LanguageId == null : x.Language!.StreamId == languageId.Value)
        && x.UniqueNameNormalized == uniqueName.Normalized)
      .Select(x => x.Content!.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new ContentId(streamId);
  }

  public async Task<ContentDto> ReadAsync(Content content, CancellationToken cancellationToken)
  {
    return await ReadAsync(content.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The content entity 'StreamId={content.Id}' was not found.");
  }
  public async Task<ContentDto?> ReadAsync(ContentId id, CancellationToken cancellationToken)
  {
    ContentEntity? entity = await _database.Contents.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.ContentType).ThenInclude(x => x!.Realm)
      .Include(x => x.ContentType!).ThenInclude(x => x.Fields).ThenInclude(x => x.FieldType).ThenInclude(x => x!.Realm)
      .Include(x => x.Locales).ThenInclude(x => x.Language).ThenInclude(x => x!.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return entity is null ? null : await MapAsync(entity, cancellationToken);
  }
  public async Task<ContentDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ContentEntity? entity = await _database.Contents.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.ContentType).ThenInclude(x => x!.Realm)
      .Include(x => x.ContentType!).ThenInclude(x => x.Fields).ThenInclude(x => x.FieldType).ThenInclude(x => x!.Realm)
      .Include(x => x.Locales).ThenInclude(x => x.Language).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return entity is null ? null : await MapAsync(entity, cancellationToken);
  }

  public async Task<SearchResults<ContentLocaleDto>> SearchLocalesAsync(SearchContentLocalesPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<ContentLocaleEntity> query = _database.ContentLocales.AsNoTracking()
      .Include(x => x.Content).ThenInclude(x => x!.Realm)
      .Include(x => x.Content!).ThenInclude(x => x.ContentType).ThenInclude(x => x!.Realm)
      .Include(x => x.Language).ThenInclude(x => x!.Realm);

    if (_applicationContext.RealmId is null)
    {
      query = query.Where(x => x.Content!.RealmId == null);
    }
    else
    {
      Guid realmId = _applicationContext.RealmId.ToGuid();
      query = query.Where(x => x.Content!.Realm!.Id == realmId);
    }

    query = query
      .ApplyIdFilter(payload.Ids, x => x.Content!.Id)
      .ApplyTextSearch(payload.Search, pattern => locale
        => EF.Functions.Like(locale.UniqueName, pattern, @"\")
        || EF.Functions.Like(locale.DisplayName, pattern, @"\"));

    if (payload.ContentTypeId.HasValue)
    {
      Guid contentTypeId = payload.ContentTypeId.Value;
      query = query.Where(x => x.Content!.ContentType!.Id == contentTypeId);
    }

    if (payload.LanguageId.HasValue)
    {
      Guid languageId = payload.LanguageId.Value;
      query = query.Where(x => x.Language!.Id == languageId);
    }
    else
    {
      query = query.Where(x => x.LanguageId == null);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<ContentLocaleDto>(total);
    }

    IOrderedQueryable<ContentLocaleEntity>? ordered = null;
    foreach (SortOption<ContentSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case ContentSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case ContentSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.UniqueName) : query.OrderBy(x => x.DisplayName ?? x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.DisplayName ?? x.UniqueName));
          break;
        case ContentSort.UniqueName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueName) : query.OrderBy(x => x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueName) : ordered.ThenBy(x => x.UniqueName));
          break;
        case ContentSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.ContentLocaleId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    ContentLocaleEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<ContentLocaleDto> locales = await MapAsync(entities, cancellationToken);

    return new SearchResults<ContentLocaleDto>(locales, total);
  }

  private async Task<ContentDto> MapAsync(ContentEntity content, CancellationToken cancellationToken)
  {
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(content.GetActorIds(), cancellationToken);
    Mapper mapper = new(actors);
    return mapper.ToContent(content);
  }

  private async Task<IReadOnlyCollection<ContentLocaleDto>> MapAsync(IEnumerable<ContentLocaleEntity> locales, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = locales.SelectMany(locale => locale.GetActorIds(skipContent: false));
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return locales.Select(mapper.ToSearchContentLocale).ToList().AsReadOnly();
  }
}
