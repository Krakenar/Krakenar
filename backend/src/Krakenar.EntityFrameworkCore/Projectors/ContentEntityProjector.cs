using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Localization;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class ContentEntityProjector : IProjector<ContentId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public ContentEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(ContentId contentId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    ContentEntity? content = await _database.Contents
      .Include(x => x.Locales).ThenInclude(x => x.Language)
      .SingleOrDefaultAsync(x => x.StreamId == contentId.Value, cancellationToken);

    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is ContentCreated created)
      {
        if (content is not null)
        {
          throw new InvalidStreamVersionException(content, expectedVersion);
        }

        ContentTypeEntity contentType = await FindContentTypeAsync(created.ContentTypeId, cancellationToken);
        content = new ContentEntity(contentId, _applicationContext.RealmRowId, contentType, created);
        _database.Contents.Add(content);
      }
      else if (content is null)
      {
        throw new InvalidStreamVersionException(contentId.Value, expectedVersion);
      }
      else if (content.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(content, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case ContentDeleted:
            _database.Contents.Remove(content);
            break;
          case ContentLocaleChanged localeChanged:
            LanguageEntity? language = await FindLanguageAsync(localeChanged.LanguageId, cancellationToken);
            content.Apply(language, localeChanged);
            break;
          case ContentLocaleRemoved localeRemoved:
            content.Apply(localeRemoved);
            break;
          default:
            throw new EventNotSupportedException<ContentEntity>(change);
        }
      }
    }
  }

  private async Task<ContentTypeEntity> FindContentTypeAsync(ContentTypeId contentTypeId, CancellationToken cancellationToken)
  {
    return await _database.ContentTypes.SingleOrDefaultAsync(x => x.StreamId == contentTypeId.Value, cancellationToken)
      ?? throw new InvalidOperationException($"The content type entity 'StreamId={contentTypeId}' was not found.");
  }

  private async Task<LanguageEntity?> FindLanguageAsync(LanguageId? languageId, CancellationToken cancellationToken)
  {
    if (languageId is null)
    {
      return null;
    }

    return await _database.Languages.SingleOrDefaultAsync(x => x.StreamId == languageId.Value, cancellationToken)
      ?? throw new InvalidOperationException($"The language entity 'StreamId={languageId}' was not found.");
  }
}
