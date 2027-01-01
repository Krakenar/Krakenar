using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class LanguageQuerier : ILanguageQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public LanguageQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<bool> DefaultExistsAsync(CancellationToken cancellationToken)
  {
    return await _database.Languages
      .WhereRealm(_applicationContext.RealmId)
      .AnyAsync(x => x.IsDefault, cancellationToken);
  }

  public async Task<Locale> FindDefaultLocaleAsync(RealmId? realmId = null, CancellationToken cancellationToken = default)
  {
    string code = await _database.Languages
      .Where(x => realmId == null ? x.RealmId == null : x.Realm!.StreamId == realmId.Value)
      .Where(x => x.IsDefault)
      .Select(x => x.Code)
      .SingleOrDefaultAsync(cancellationToken)
      ?? throw new InvalidOperationException($"The default language entity for realm 'Id={realmId?.Value ?? "<null>"}' was not found.");
    return new Locale(code);
  }

  public async Task<LanguageId?> FindIdAsync(Locale locale, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Languages
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.CodeNormalized == locale.CodeNormalized)
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new LanguageId(streamId);
  }

  public async Task<LanguageDto> ReadAsync(Language language, CancellationToken cancellationToken)
  {
    return await ReadAsync(language.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The language entity 'StreamId={language.Id}' was not found.");
  }
  public async Task<LanguageDto?> ReadAsync(LanguageId id, CancellationToken cancellationToken)
  {
    LanguageEntity? language = await _database.Languages.AsNoTracking()
      .Include(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return language is null ? null : await MapAsync(language, cancellationToken);
  }
  public async Task<LanguageDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    LanguageEntity? language = await _database.Languages.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return language is null ? null : await MapAsync(language, cancellationToken);
  }
  public async Task<LanguageDto?> ReadAsync(string locale, CancellationToken cancellationToken)
  {
    LanguageEntity? language = await _database.Languages.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.CodeNormalized == Locale.Normalize(locale), cancellationToken);
    return language is null ? null : await MapAsync(language, cancellationToken);
  }
  public async Task<LanguageDto> ReadDefaultAsync(CancellationToken cancellationToken)
  {
    LanguageEntity language = await _database.Languages.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.IsDefault, cancellationToken)
      ?? throw new InvalidOperationException($"The default language entity for realm 'Id={_applicationContext.RealmId?.Value ?? "<null>"}' was not found.");
    return await MapAsync(language, cancellationToken);
  }

  public async Task<SearchResults<LanguageDto>> SearchAsync(SearchLanguagesPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<LanguageEntity> query = _database.Languages.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => language
        => EF.Functions.Like(language.Code, pattern, @"\")
        || EF.Functions.Like(language.DisplayName, pattern, @"\")
        || EF.Functions.Like(language.EnglishName, pattern, @"\")
        || EF.Functions.Like(language.NativeName, pattern, @"\"));

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<LanguageDto>(total);
    }

    IOrderedQueryable<LanguageEntity>? ordered = null;
    foreach (SortOption<LanguageSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case LanguageSort.Code:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.Code) : query.OrderBy(x => x.Code))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.Code) : ordered.ThenBy(x => x.Code));
          break;
        case LanguageSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case LanguageSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName) : query.OrderBy(x => x.DisplayName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName) : ordered.ThenBy(x => x.DisplayName));
          break;
        case LanguageSort.EnglishName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.EnglishName) : query.OrderBy(x => x.EnglishName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.EnglishName) : ordered.ThenBy(x => x.EnglishName));
          break;
        case LanguageSort.NativeName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.NativeName) : query.OrderBy(x => x.NativeName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.NativeName) : ordered.ThenBy(x => x.NativeName));
          break;
        case LanguageSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName) : ordered.ThenBy(x => x.LanguageId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    LanguageEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<LanguageDto> languages = await MapAsync(entities, cancellationToken);

    return new SearchResults<LanguageDto>(languages, total);
  }

  private async Task<LanguageDto> MapAsync(LanguageEntity language, CancellationToken cancellationToken)
  {
    return (await MapAsync([language], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<LanguageDto>> MapAsync(IEnumerable<LanguageEntity> languages, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = languages.SelectMany(language => language.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return languages.Select(mapper.ToLanguage).ToList().AsReadOnly();
  }
}
