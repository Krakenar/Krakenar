using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Localization;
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
    return await _database.Languages.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .AnyAsync(x => x.IsDefault, cancellationToken);
  }

  public async Task<LanguageId?> FindIdAsync(Locale locale, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Languages.AsNoTracking()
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
      ?? throw new InvalidOperationException($"The default language entity for realm 'Id={_applicationContext.RealmId?.Value ?? "<null>"}' could not be found.");
    return await MapAsync(language, cancellationToken);
  }

  public async Task<SearchResults<LanguageDto>> SearchAsync(SearchLanguagesPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): search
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
