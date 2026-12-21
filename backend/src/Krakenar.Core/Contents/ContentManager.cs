using Krakenar.Core.Contents.Events;
using Krakenar.Core.Localization;

namespace Krakenar.Core.Contents;

public interface IContentManager
{
  Task SaveAsync(Content content, ContentType? contentType = null, CancellationToken cancellationToken = default);
}

public class ContentManager : IContentManager
{
  protected virtual IContentQuerier ContentQuerier { get; }
  protected virtual IContentRepository ContentRepository { get; }

  public ContentManager(IContentQuerier contentQuerier, IContentRepository contentRepository)
  {
    ContentQuerier = contentQuerier;
    ContentRepository = contentRepository;
  }

  public virtual async Task SaveAsync(Content content, ContentType? contentType = null, CancellationToken cancellationToken = default)
  {
    HashSet<LanguageId?> languageIds = [];
    foreach (DomainEvent change in content.Changes)
    {
      switch (change)
      {
        case ContentCreated:
          languageIds.Add(null);
          break;
        case ContentLocaleChanged localeChanged:
          languageIds.Add(localeChanged.LanguageId);
          break;
      }
    }

    foreach (LanguageId? languageId in languageIds)
    {
      ContentLocale locale = languageId is null ? content.Invariant : content.FindLocale(languageId);
      ContentId? conflictId = await ContentQuerier.FindIdAsync(content.ContentTypeId, languageId, locale.UniqueName, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, content.Id))
      {
        throw new ContentUniqueNameAlreadyUsedException(content, languageId, conflictId, locale.UniqueName);
      }
    }

    await ContentRepository.SaveAsync(content, cancellationToken);
  }
}
