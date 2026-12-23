using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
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
      .Include(x => x.Content)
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
      .Include(x => x.Content)
      .Where(x => contentIds.Contains(x.ContentId))
      .ToArrayAsync(cancellationToken);
    return contents.Length < 1 ? null : await MapAsync(contents, cancellationToken);
  }

  private async Task<PublishedContentDto> MapAsync(IEnumerable<PublishedContentEntity> contents, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = contents.SelectMany(content => content.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return mapper.ToPublishedContent(contents);
  }
}
