using Krakenar.Core.Contents.Events;

namespace Krakenar.Core.Contents;

public interface IContentTypeManager
{
  Task<ContentType> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken = default);
  Task SaveAsync(ContentType contentType, CancellationToken cancellationToken = default);
}

public class ContentTypeManager : IContentTypeManager // TODO(fpion): merge with ContentManager
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IContentTypeQuerier ContentTypeQuerier { get; }
  protected virtual IContentTypeRepository ContentTypeRepository { get; }

  public ContentTypeManager(IApplicationContext applicationContext, IContentTypeQuerier contentTypeQuerier, IContentTypeRepository contentTypeRepository)
  {
    ApplicationContext = applicationContext;
    ContentTypeQuerier = contentTypeQuerier;
    ContentTypeRepository = contentTypeRepository;
  }

  public virtual async Task<ContentType> FindAsync(string idOrUniqueName, string propertyName, CancellationToken cancellationToken)
  {
    if (Guid.TryParse(idOrUniqueName, out Guid entityId))
    {
      ContentTypeId contentTypeId = new(ApplicationContext.RealmId, entityId);
      ContentType? contentType = await ContentTypeRepository.LoadAsync(contentTypeId, cancellationToken);
      if (contentType is not null)
      {
        return contentType;
      }
    }

    return await ContentTypeRepository.LoadAsync(idOrUniqueName, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.RealmId, ContentType.EntityType, idOrUniqueName, propertyName);
  }

  public virtual async Task SaveAsync(ContentType contentType, CancellationToken cancellationToken)
  {
    if (contentType.Changes.Any(change => change is ContentTypeCreated || change is ContentTypeUniqueNameChanged))
    {
      ContentTypeId? conflictId = await ContentTypeQuerier.FindIdAsync(contentType.UniqueName.Value, cancellationToken);
      if (conflictId is not null && !Equals(conflictId, contentType.Id))
      {
        throw new UniqueNameAlreadyUsedException(contentType, conflictId);
      }
    }

    await ContentTypeRepository.SaveAsync(contentType, cancellationToken);
  }
}
