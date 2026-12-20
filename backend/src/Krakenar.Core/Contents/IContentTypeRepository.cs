namespace Krakenar.Core.Contents;

public interface IContentTypeRepository
{
  Task<ContentType?> LoadAsync(ContentTypeId id, CancellationToken cancellationToken = default);
  Task<ContentType?> LoadAsync(string uniqueName, CancellationToken cancellationToken = default);
  Task<IReadOnlyCollection<ContentType>> LoadAsync(IEnumerable<ContentTypeId> ids, CancellationToken cancellationToken = default);

  Task SaveAsync(ContentType contentType, CancellationToken cancellationToken = default);
  Task SaveAsync(IEnumerable<ContentType> contentTypes, CancellationToken cancellationToken = default);
}
