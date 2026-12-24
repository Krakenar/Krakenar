using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal class PublishedContentQuerier : IPublishedContentQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public PublishedContentQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<PublishedContentDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    PublishedContentEntity[] contents = await _database.PublishedContents.AsNoTracking()
      .Include(x => x.Content).ThenInclude(x => x!.ContentType).ThenInclude(x => x!.Fields).ThenInclude(x => x.FieldType)
      .Include(x => x.Language)
      .Where(x => x.Content!.RealmId == _applicationContext.RealmRowId && x.Content!.Id == id)
      .ToArrayAsync(cancellationToken);
    return contents.Length < 1 ? null : await MapAsync(contents, cancellationToken);
  }

  public async Task<PublishedContentDto?> ReadAsync(PublishedContentKey key, CancellationToken cancellationToken)
  {
    bool contentTypeIdParsed = Guid.TryParse(key.ContentType, out Guid contentTypeId);
    string contentTypeName = UniqueName.Normalize(key.ContentType);
    IQueryable<int> contentTypeRowIds = _database.ContentTypes
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => (contentTypeIdParsed && x.Id == contentTypeId) || x.UniqueNameNormalized == contentTypeName)
      .Select(x => x.ContentTypeId);

    string uniqueNameNormalized = UniqueName.Normalize(key.UniqueName);
    IQueryable<PublishedContentEntity> matches = _database.PublishedContents
      .Where(x => x.Content!.RealmId == _applicationContext.RealmRowId
        && contentTypeRowIds.Contains(x.ContentTypeId)
        && x.UniqueNameNormalized == uniqueNameNormalized);

    if (string.IsNullOrWhiteSpace(key.Language) || ContentHelper.IsInvariant(key.Language))
    {
      matches = matches.Where(x => x.LanguageId == null);
    }
    else
    {
      bool languageIdParsed = Guid.TryParse(key.Language, out Guid languageId);
      string? languageCodeNormalized = Locale.Normalize(key.Language);

      IQueryable<int> languageRowIds = _database.Languages
        .WhereRealm(_applicationContext.RealmId)
        .Where(x => (languageIdParsed && x.Id == languageId) || x.CodeNormalized == languageCodeNormalized)
        .Select(x => x.LanguageId);

      matches = matches.Where(x => x.LanguageId.HasValue && languageRowIds.Contains(x.LanguageId.Value));
    }

    IQueryable<int> contentIds = matches.Select(x => x.ContentId);
    PublishedContentEntity[] contents = await _database.PublishedContents.AsNoTracking()
      .Include(x => x.Content).ThenInclude(x => x!.ContentType).ThenInclude(x => x!.Fields).ThenInclude(x => x.FieldType)
      .Include(x => x.Language)
      .Where(x => contentIds.Contains(x.ContentId))
      .ToArrayAsync(cancellationToken);
    return contents.Length < 1 ? null : await MapAsync(contents, cancellationToken);
  }

  public async Task<SearchResults<PublishedContentLocaleDto>> SearchAsync(SearchPublishedContentsPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<PublishedContentEntity> query = _database.PublishedContents.AsNoTracking()
      .Include(x => x.Content).ThenInclude(x => x!.ContentType)
      .Include(x => x.Language)
      .Where(x => x.Content!.RealmId == _applicationContext.RealmRowId)
      .ApplyIdFilter(payload.Ids, x => x.Content!.Id)
      .ApplyTextSearch(payload.Search, pattern => published
        => EF.Functions.Like(published.UniqueName, pattern, @"\")
        || EF.Functions.Like(published.DisplayName, pattern, @"\"));

    if (payload.ContentTypeId.HasValue)
    {
      Guid contentTypeId = payload.ContentTypeId.Value;
      query = query.Where(x => x.ContentType!.Id == contentTypeId);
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
      return new SearchResults<PublishedContentLocaleDto>(total);
    }

    IOrderedQueryable<PublishedContentEntity>? ordered = null;
    foreach (SortOption<PublishedContentSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case PublishedContentSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.UniqueName) : query.OrderBy(x => x.DisplayName ?? x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.DisplayName ?? x.UniqueName));
          break;
        case PublishedContentSort.PublishedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.PublishedOn) : query.OrderBy(x => x.PublishedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.PublishedOn) : ordered.ThenBy(x => x.PublishedOn));
          break;
        case PublishedContentSort.UniqueName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueName) : query.OrderBy(x => x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueName) : ordered.ThenBy(x => x.UniqueName));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.ContentLocaleId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    PublishedContentEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<PublishedContentLocaleDto> locales = await MapLocalesAsync(entities, cancellationToken);

    return new SearchResults<PublishedContentLocaleDto>(locales, total);
  }

  private async Task<PublishedContentDto> MapAsync(IEnumerable<PublishedContentEntity> contents, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = contents.SelectMany(content => content.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    PublishedMapper mapper = new(actors);
    return mapper.ToContent(contents, mapLocales: true);
  }

  private async Task<IReadOnlyCollection<PublishedContentLocaleDto>> MapLocalesAsync(IEnumerable<PublishedContentEntity> locales, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = locales.SelectMany(locale => locale.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    PublishedMapper mapper = new(actors);
    return locales.Select(locale => mapper.ToContentLocale(locale, mapContent: true)).ToList().AsReadOnly();
  }
}
